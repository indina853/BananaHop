using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;

namespace BabyMonkey;

public static class PlistParser
{
    public static object Parse(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }

        string text = File.ReadAllText(filePath);
        return ParseText(text);
    }

    public static object ParseText(string text)
    {
        XDocument doc = XDocument.Parse(text);
        XElement root = doc.Root;
        if (root == null)
        {
            return null;
        }

        XElement firstChild = null;
        foreach (XElement el in root.Elements())
        {
            firstChild = el;
            break;
        }

        if (firstChild == null)
        {
            return null;
        }

        return ParseElement(firstChild);
    }

    private static object ParseElement(XElement element)
    {
        string name = element.Name.LocalName;
        switch (name)
        {
            case "dict":
                Dictionary<string, object> dict = new Dictionary<string, object>();
                string currentKey = null;
                foreach (XElement child in element.Elements())
                {
                    if (child.Name.LocalName == "key")
                    {
                        currentKey = child.Value;
                    }
                    else if (currentKey != null)
                    {
                        dict[currentKey] = ParseElement(child);
                        currentKey = null;
                    }
                }
                return dict;

            case "array":
                List<object> list = new List<object>();
                foreach (XElement child in element.Elements())
                {
                    list.Add(ParseElement(child));
                }
                return list;

            case "string":
                return element.Value;

            case "integer":
                if (long.TryParse(element.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lVal))
                {
                    return lVal;
                }
                return 0L;

            case "real":
                if (double.TryParse(element.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double dVal))
                {
                    return dVal;
                }
                return 0.0;

            case "true":
                return true;

            case "false":
                return false;

            default:
                return element.Value;
        }
    }
}
