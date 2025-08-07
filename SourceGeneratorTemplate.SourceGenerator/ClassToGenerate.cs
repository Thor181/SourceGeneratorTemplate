using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SourceGeneratorTemplate.SourceGenerator
{
    public readonly record struct ClassToGenerate
    {
        public readonly string Namespace;
        public readonly string Name;
        public readonly string AttributeParameter;

        public ClassToGenerate(string @namespace, string name, string attributeParameter)
        {
            Namespace = @namespace;
            Name = name;
            AttributeParameter = attributeParameter;
        }
    }
}
