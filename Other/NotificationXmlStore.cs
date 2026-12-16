// NotificationXmlStore.cs
// Caderno XML da Torneira (secção 4 do enunciado): grava cada aviso recebido em notifications.xml
// e valida-o contra notifications.xsd. Um aviso que não respeita o esquema não é gravado.
//
// Para usar na app da Torneira: incluir este ficheiro e o notifications.xsd no projeto
// (o .xsd com CopyToOutputDirectory) e chamar Append(...) sempre que chega um aviso.
//
// Formato do aviso combinado com a Pessoa 4 (envio dos avisos e app da Torneira).
// Segue o que o enunciado exige no aviso: tipo de evento, data-record afetado e path completo.

using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Collections.Generic;
using System;
using System.IO;

namespace Solid.Notifications;

/// <summary>Data-record tal como vem no aviso (propriedades oficiais do enunciado).</summary>
public record DataRecordInfo(
    string ResourceName,
    string ContentType,
    string Content,
    string DtCreation,
    string? DtExpiration);

/// <summary>Decisão da torneira num aviso de criação.</summary>
public record ValveDecision(decimal Humidity, decimal Threshold, bool ValveOn);

/// <summary>Um aviso recebido pela torneira.</summary>
/// <param name="Event">"creation" ou "deletion".</param>
/// <param name="ResourcePath">Path completo do data-record, ex. /api/solid/irrigation/humidity/dr1.</param>
/// <param name="Resource">O data-record afetado.</param>
/// <param name="Decision">Só nos avisos de criação; null nos de eliminação.</param>
public record ValveNotification(
    string Event,
    string ResourcePath,
    DataRecordInfo Resource,
    ValveDecision? Decision = null);

/// <summary>Resultado da gravação: Saved = false quando o aviso não respeita o XSD.</summary>
public record XmlSaveResult(bool Saved, IReadOnlyList<string> Errors);

public class NotificationXmlStore
{
    private const string DateFormat = "yyyy-MM-ddTHH:mm:ss";

    private readonly string _xmlPath;
    private readonly XmlSchemaSet _schemas = new();
    private readonly object _lock = new();

    /// <param name="xmlPath">Ficheiro onde os avisos são gravados (criado se não existir).</param>
    /// <param name="xsdPath">Esquema notifications.xsd.</param>
    public NotificationXmlStore(string xmlPath, string xsdPath)
    {
        _xmlPath = xmlPath;
        _schemas.Add(null, xsdPath);
        _schemas.Compile();
    }

    /// <summary>
    /// Acrescenta o aviso ao ficheiro. Primeiro valida o aviso sozinho contra o XSD:
    /// se for inválido não grava e devolve os erros.
    /// </summary>
    public XmlSaveResult Append(ValveNotification notification)
    {
        var element = ToXml(notification);

        // Valida o aviso dentro de um documento só com ele, para não gravar lixo no ficheiro
        var errors = Validate(new XDocument(new XElement("notifications", element)));
        if (errors.Count > 0)
            return new XmlSaveResult(false, errors);

        // Os avisos podem chegar em paralelo (HTTP/MQTT): uma gravação de cada vez
        lock (_lock)
        {
            var document = File.Exists(_xmlPath)
                ? XDocument.Load(_xmlPath)
                : new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("notifications"));

            document.Root!.Add(element);
            document.Save(_xmlPath);
        }

        return new XmlSaveResult(true, Array.Empty<string>());
    }

    /// <summary>Valida o ficheiro inteiro contra o XSD (lista vazia = válido).</summary>
    public IReadOnlyList<string> ValidateFile()
    {
        if (!File.Exists(_xmlPath))
            return new[] { $"O ficheiro {_xmlPath} não existe." };

        lock (_lock)
        {
            return Validate(XDocument.Load(_xmlPath, LoadOptions.SetLineInfo));
        }
    }

    private List<string> Validate(XDocument document)
    {
        var errors = new List<string>();
        document.Validate(_schemas, (_, e) =>
            errors.Add(e.Exception?.LineNumber > 0
                ? $"Linha {e.Exception.LineNumber}: {e.Message}"
                : e.Message));
        return errors;
    }

    private static XElement ToXml(ValveNotification n)
    {
        var element = new XElement("notification",
            new XElement("received-at", DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture)),
            new XElement("event", n.Event),
            new XElement("resource-path", n.ResourcePath),
            new XElement("resource",
                new XElement("res-type", "data-record"),
                new XElement("resource-name", n.Resource.ResourceName),
                new XElement("content-type", n.Resource.ContentType),
                new XElement("content", n.Resource.Content),
                new XElement("dt-creation", n.Resource.DtCreation),
                new XElement("dt-expiration", n.Resource.DtExpiration ?? "")));

        if (n.Decision != null)
        {
            element.Add(new XElement("decision",
                new XElement("humidity", n.Decision.Humidity.ToString(CultureInfo.InvariantCulture)),
                new XElement("threshold", n.Decision.Threshold.ToString(CultureInfo.InvariantCulture)),
                new XElement("valve-state", n.Decision.ValveOn ? "ON" : "OFF")));
        }

        return element;
    }
}
