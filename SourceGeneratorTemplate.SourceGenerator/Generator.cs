using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace SourceGeneratorTemplate.SourceGenerator
{
    [Generator]
    public class Generator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            //Когда вызывается:
            //Сразу после инициализации генератора, до начала анализа кода.
            //Для чего используется:
            //Генерация кода, который должен быть доступен с самого начала компиляции (например, атрибуты, базовые классы).
            //Добавление статического кода, не зависящего от анализа исходников.
            context.RegisterPostInitializationOutput((ctx) =>
            {
                ctx.AddSource("MarkerAttribute_.g.cs", Code.SourceTextUtf8(Code.MarkerAttribute));
            });

            //Создать провайдер синтаксиса.
            //  Имеет параметр predicate для фильтрации SyntaxNode
            //  И transform для преобразования SyntaxNode в удобное представление для генерации
            //Также можно вызвать метод .Collect() для преобразования потока данных в ImmutableArray<T>
            IncrementalValuesProvider<ClassToGenerate?> classesToGenerate = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: (node, token) => node is ClassDeclarationSyntax asClass && asClass.AttributeLists.Count > 0,
                transform: (ctx, token) => TransformToClassToGenerateModel(ctx)
            ).Where(x => x != null);

            //Когда вызывается:
            //На этапе генерации кода после анализа.
            //Для чего используется:
            //Генерация вспомогательного кода, который не должен быть виден пользователю (например, внутренние хелперы).
            //Код добавляется в сборку, но не в IntelliSense.
            context.RegisterImplementationSourceOutput(classesToGenerate, (ctx, source) =>
            {
                ClassToGenerate model = (ClassToGenerate)source;
                ctx.AddSource(model.Name + "Helpers.g.cs", $"internal static class {model.Name}Helpers {{  }}");
            });

            //Когда вызывается:
            //После анализа кода, на этапе генерации.
            //Для чего используется:
            //Основной метод для генерации кода на основе анализа исходников.
            //Генерируемый код будет виден в проекте и в IntelliSense.
            context.RegisterSourceOutput(classesToGenerate, (ctx, source) =>
            {
                ClassToGenerate model = (ClassToGenerate)source;

                var sb = new StringBuilder();

                    sb.AppendLine($@"
namespace {model.Namespace}
{{
    public partial class {model.Name}
    {{
        public string {model.AttributeParameter};
    }}
}}
");

                var code = sb.ToString();

                ctx.AddSource(model.Name + ".g.cs", SourceText.From(code, Encoding.UTF8));
            });
        }

        private ClassToGenerate? TransformToClassToGenerateModel(GeneratorSyntaxContext context)
        {
            //SyntaxTree
            //SyntaxNode - Базовый класс для всех "узлов" синтаксического дерева.
            //SyntaxToken - Конкретный элемент кода: идентификатор, ключевое слово, скобка, оператор и т.д.
            //  Text - текст токена;
            //  Kind() - тип токена (SyntaxKind);
            //  LeadingTrivia, TrailingTrivia - пробелы, комментарии т.п.
            //SyntaxTrivia - Вспомогательная информация: комментарии, пробелы, переводы строк и т.д.
            //SyntaxKind - Перечисление всех возможных узлов и токенов синтаксиса.
            //CompilationUnitSyntax = Коренвой узел для C# файла.
            //  Содержит директивы using, объявления пространств имен, классы и др.
            //  Это самый верхний SyntaxNode в дереве.

            //SemanticModel
            //Symbol - семантическое представление программных сущностей: классов, методов, переменных, пространств имен и т.д.
            //Если SyntaxNode - это "сырой код", то Symbol - это его смысл в контексте компиляции.
            //Все символы наследуются от ISymbol
            //  INamedTypeSymbol - класс;
            //  IMethodSymbol - метод, конструктор;
            //  ILocalSymbol - переменная;
            //  IPropertySymbol - свойство;
            //  INamespaceSymbol - пространство имен.
            //SemanticModel.GetSymbolInfo() - получить символ на который ссылается идентификатор/выражение.
            //SemanticModel.GetDeclaredSymbol() - символы, который объявляет синтаксис (например, метод, класс).

            //Если нужна отладка генератора
#if DEBUG
            //if (!Debugger.IsAttached)
            //    Debugger.Launch();
#endif

            //Проверить, что SyntaxNode является объявлением класса
            if (context.Node is not ClassDeclarationSyntax classSyntax)
                return null;

            //SemanticModel.GetDeclaredSymbol() - символы, который объявляет синтаксис (например, метод, класс).
            //Здесь символ - это уже объявление синтаксиса, то есть не ссылка куда-то, а именно объявление.
            //Получить символ класса
            if (context.SemanticModel.GetDeclaredSymbol(classSyntax) is not INamedTypeSymbol classSymbol)
                return null;

            //ToDispayString() - полное имя символа, включая namespace: SourceGeneratorTemplate.SourceGenerator.Generated.MarkerAttribute
            //SymbolDisplayFormat.FullyQualifiedFormat - полное имя символа, включая namespace и global: global::SourceGeneratorTemplate.SourceGenerator.Generated.MarkerAttribute
            //SymbolDisplayFormat.MinimallyQualifiedFormat - короткое имя символа: MarkerAttribute
            var classNamespace = classSymbol.ContainingNamespace.ToDisplayString();
            var classShortName = classSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

            //Проход по атрибутам класса
            foreach (var attributeListSyntax in classSyntax.AttributeLists)
            {
                foreach (var attributeSyntax in attributeListSyntax.Attributes)
                {
                    //SemanticModel.GetSymbolInfo() - получить символ на который ссылается идентификатор / выражение. 
                    //Здесь символ ссылается на конструктор в классе атрибута
                    //Найти символ конструктора атрибута: [MarkerAttribute("name")] <-
                    if (context.SemanticModel.GetSymbolInfo(attributeSyntax).Symbol is not IMethodSymbol attributeConstructorSymbol)
                        continue;

                    //Класс атрибута: class MarkerAttribute : Attribute
                    INamedTypeSymbol attributeClass = attributeConstructorSymbol.ContainingType;
                    
                    var attributeClassFullName = attributeClass.ToDisplayString();

                    if (attributeClassFullName == Code.MarkerAttributeFullName)
                    {
                        var attributeClassShortName = attributeClass.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

                        //Получить атрибуты символа
                        //GetAttributes() возвращает атрибуты, примененные к символу
                        AttributeData? attributeData = classSymbol.GetAttributes()
                            .Where(x => x.AttributeClass != null)
                            .FirstOrDefault(x => x.AttributeClass!.Name == attributeClassShortName);

                        //Значение первого аргумента конструктора атрибута
                        object? constructorArg = attributeData.ConstructorArguments[0].Value;

                        return new ClassToGenerate(classNamespace, classShortName, (string)constructorArg!);
                    }
                }
            }

            return null;
        }
    }
}
