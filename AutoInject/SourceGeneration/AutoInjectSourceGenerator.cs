using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace AutoInject.SourceGeneration
{
    /// <summary>
    /// Source generator that creates compile-time dependency injection metadata
    /// Eliminates runtime reflection overhead for better performance
    /// </summary>
    [Generator]
    public class AutoInjectSourceGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            // Find all classes with AutoInject or AutoInjectIntercept attributes
            var autoInjectClasses = context.SyntaxProvider
                .CreateSyntaxProvider(
                    predicate: static (s, _) => IsClassWithAutoInjectAttribute(s),
                    transform: static (ctx, _) => GetAutoInjectClassInfo(ctx))
                .Where(static m => m is not null);

            // Generate the injection metadata
            context.RegisterSourceOutput(autoInjectClasses.Collect(), 
                static (spc, classes) => GenerateInjectionMetadata(spc, classes));
        }

        private static bool IsClassWithAutoInjectAttribute(SyntaxNode node)
        {
            if (node is not ClassDeclarationSyntax classDeclaration)
                return false;

            return classDeclaration.AttributeLists
                .SelectMany(al => al.Attributes)
                .Any(attr => 
                {
                    var name = attr.Name.ToString();
                    return name.Contains("AutoInject") || name.Contains("AutoInjectIntercept");
                });
        }

        private static AutoInjectClassInfo? GetAutoInjectClassInfo(GeneratorSyntaxContext context)
        {
            var classDeclaration = (ClassDeclarationSyntax)context.Node;
            var semanticModel = context.SemanticModel;
            
            var classSymbol = semanticModel.GetDeclaredSymbol(classDeclaration);
            if (classSymbol == null)
                return null;

            var hasAutoInject = HasAttribute(classSymbol, "AutoInjectAttribute");
            var hasAutoInjectIntercept = HasAttribute(classSymbol, "AutoInjectInterceptAttribute");
            
            if (!hasAutoInject && !hasAutoInjectIntercept)
                return null;

            var injectableMembers = GetInjectableMembers(classSymbol);
            
            return new AutoInjectClassInfo
            {
                ClassName = classSymbol.Name,
                FullTypeName = classSymbol.ToDisplayString(),
                Namespace = classSymbol.ContainingNamespace.ToDisplayString(),
                HasAutoInject = hasAutoInject,
                HasAutoInjectIntercept = hasAutoInjectIntercept,
                InjectableMembers = injectableMembers
            };
        }

        private static bool HasAttribute(INamedTypeSymbol classSymbol, string attributeName)
        {
            return classSymbol.GetAttributes()
                .Any(attr => attr.AttributeClass?.Name == attributeName);
        }

        private static List<InjectableMemberInfo> GetInjectableMembers(INamedTypeSymbol classSymbol)
        {
            var members = new List<InjectableMemberInfo>();

            // Get injectable properties
            foreach (var property in classSymbol.GetMembers().OfType<IPropertySymbol>()
                .Where(p => p.SetMethod != null && HasInjectableAttribute(p)))
            {
                members.Add(new InjectableMemberInfo
                {
                    Name = property.Name,
                    TypeName = property.Type.ToDisplayString(),
                    MemberType = "Property",
                    IsNullable = property.Type.CanBeReferencedByName && property.NullableAnnotation == NullableAnnotation.Annotated
                });
            }

            // Get injectable fields
            foreach (var field in classSymbol.GetMembers().OfType<IFieldSymbol>()
                .Where(f => !f.IsReadOnly && HasInjectableAttribute(f)))
            {
                members.Add(new InjectableMemberInfo
                {
                    Name = field.Name,
                    TypeName = field.Type.ToDisplayString(),
                    MemberType = "Field",
                    IsNullable = field.Type.CanBeReferencedByName && field.NullableAnnotation == NullableAnnotation.Annotated
                });
            }

            return members;
        }

        private static bool HasInjectableAttribute(ISymbol member)
        {
            return member.GetAttributes()
                .Any(attr => attr.AttributeClass?.Name == "InjectableAttribute");
        }

        private static void GenerateInjectionMetadata(SourceProductionContext context, 
            ImmutableArray<AutoInjectClassInfo?> classes)
        {
            var validClasses = classes.Where(c => c != null).Cast<AutoInjectClassInfo>().ToList();
            
            if (!validClasses.Any())
                return;

            var sourceBuilder = new StringBuilder();
            
            sourceBuilder.AppendLine("// <auto-generated />");
            sourceBuilder.AppendLine("using System;");
            sourceBuilder.AppendLine("using System.Collections.Generic;");
            sourceBuilder.AppendLine("using AutoInject.Core;");
            sourceBuilder.AppendLine();
            sourceBuilder.AppendLine("namespace AutoInject.Generated");
            sourceBuilder.AppendLine("{");
            sourceBuilder.AppendLine("    /// <summary>");
            sourceBuilder.AppendLine("    /// Generated dependency injection metadata for compile-time optimization");
            sourceBuilder.AppendLine("    /// </summary>");
            sourceBuilder.AppendLine("    public static class AutoInjectMetadata");
            sourceBuilder.AppendLine("    {");
            
            // Generate injection methods for each class
            foreach (var classInfo in validClasses)
            {
                GenerateClassInjectionMethod(sourceBuilder, classInfo);
            }
            
            // Generate the main injection dispatcher
            GenerateInjectionDispatcher(sourceBuilder, validClasses);
            
            sourceBuilder.AppendLine("    }");
            sourceBuilder.AppendLine("}");

            context.AddSource("AutoInjectMetadata.g.cs", SourceText.From(sourceBuilder.ToString(), Encoding.UTF8));
        }

        private static void GenerateClassInjectionMethod(StringBuilder sourceBuilder, AutoInjectClassInfo classInfo)
        {
            var methodName = $"Inject_{classInfo.ClassName.Replace("<", "_").Replace(">", "_")}";
            
            sourceBuilder.AppendLine($"        public static void {methodName}(object instance, IDependencyInjector injector)");
            sourceBuilder.AppendLine("        {");
            sourceBuilder.AppendLine($"            if (instance is not {classInfo.FullTypeName} typedInstance) return;");
            sourceBuilder.AppendLine();
            
            foreach (var member in classInfo.InjectableMembers)
            {
                var nullCheck = member.IsNullable ? "" : "!";
                
                if (member.MemberType == "Property")
                {
                    sourceBuilder.AppendLine($"            if (typedInstance.{member.Name} is null)");
                    sourceBuilder.AppendLine("            {");
                    sourceBuilder.AppendLine($"                var service = injector.GetService<{member.TypeName}>();");
                    sourceBuilder.AppendLine($"                if (service is not null)");
                    sourceBuilder.AppendLine($"                    typedInstance.{member.Name} = service;");
                    sourceBuilder.AppendLine("            }");
                }
                else if (member.MemberType == "Field")
                {
                    sourceBuilder.AppendLine($"            if (typedInstance.{member.Name} is null)");
                    sourceBuilder.AppendLine("            {");
                    sourceBuilder.AppendLine($"                var service = injector.GetService<{member.TypeName}>();");
                    sourceBuilder.AppendLine($"                if (service is not null)");
                    sourceBuilder.AppendLine($"                    typedInstance.{member.Name} = service;");
                    sourceBuilder.AppendLine("            }");
                }
                
                sourceBuilder.AppendLine();
            }
            
            sourceBuilder.AppendLine("        }");
            sourceBuilder.AppendLine();
        }

        private static void GenerateInjectionDispatcher(StringBuilder sourceBuilder, List<AutoInjectClassInfo> classes)
        {
            sourceBuilder.AppendLine("        private static readonly Dictionary<Type, Action<object, IDependencyInjector>> InjectionMethods = new()");
            sourceBuilder.AppendLine("        {");
            
            foreach (var classInfo in classes)
            {
                var methodName = $"Inject_{classInfo.ClassName.Replace("<", "_").Replace(">", "_")}";
                sourceBuilder.AppendLine($"            {{ typeof({classInfo.FullTypeName}), {methodName} }},");
            }
            
            sourceBuilder.AppendLine("        };");
            sourceBuilder.AppendLine();
            
            sourceBuilder.AppendLine("        public static bool TryInject(object instance, IDependencyInjector injector)");
            sourceBuilder.AppendLine("        {");
            sourceBuilder.AppendLine("            var instanceType = instance.GetType();");
            sourceBuilder.AppendLine("            if (InjectionMethods.TryGetValue(instanceType, out var injectionMethod))");
            sourceBuilder.AppendLine("            {");
            sourceBuilder.AppendLine("                injectionMethod(instance, injector);");
            sourceBuilder.AppendLine("                return true;");
            sourceBuilder.AppendLine("            }");
            sourceBuilder.AppendLine("            return false;");
            sourceBuilder.AppendLine("        }");
        }
    }

    internal class AutoInjectClassInfo
    {
        public string ClassName { get; set; } = string.Empty;
        public string FullTypeName { get; set; } = string.Empty;
        public string Namespace { get; set; } = string.Empty;
        public bool HasAutoInject { get; set; }
        public bool HasAutoInjectIntercept { get; set; }
        public List<InjectableMemberInfo> InjectableMembers { get; set; } = new();
    }

    internal class InjectableMemberInfo
    {
        public string Name { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public string MemberType { get; set; } = string.Empty; // "Property" or "Field"
        public bool IsNullable { get; set; }
    }
}