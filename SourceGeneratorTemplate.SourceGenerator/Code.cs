using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SourceGeneratorTemplate.SourceGenerator
{
    public static class Code
    {
        public static SourceText SourceTextUtf8(string text) => SourceText.From(text, Encoding.UTF8);

        public const string MarkerAttributeNamespace = "SourceGeneratorTemplate.Target.Generated";
        public const string MarkerAttributeName = "MarkerAttribute";
        public const string MarkerAttributeFullName = MarkerAttributeNamespace + "." + MarkerAttributeName;

        public static string MarkerAttribute = $@"
namespace {MarkerAttributeNamespace}
{{
    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class {MarkerAttributeName} : System.Attribute
    {{
        public readonly string Name;

        public MarkerAttribute(string name)
        {{
            Name = name;
        }}
    }}
}}
";
    }


    
}

namespace SourceGeneratorTemplate.Target.Generated
{
    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class MarkerAttribute : System.Attribute
    {
        public readonly string Name;

        public MarkerAttribute(string name)
        {
            Name = name;
        }
    }
}
