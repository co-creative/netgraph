using System.Reflection;

namespace Net.Code.Graph.UnitTests.Contracts;

public sealed class PublicApiApprovalTests
{
    public static IEnumerable<(string, Type)> Packages() =>
    [
        ( "PublicApi.approved.txt", typeof(Graph) ),
        ( "PublicApi.Visualization.approved.txt", typeof(Net.Code.Graph.Visualization.GraphViewOptions<,>) ),
        ( "PublicApi.Msagl.approved.txt", typeof(Net.Code.Graph.Msagl.MsaglLayout) ),
    ];

    [Test]
    [MethodDataSource(nameof(Packages))]
    public async Task Public_api_matches_approved_baseline(string baselineFile, Type packageType)
    {
        ArgumentNullException.ThrowIfNull(packageType);
        var baselinePath = GetBaselinePath(baselineFile);
        var actual = NormalizeLineEndings(GeneratePublicApiSnapshot(packageType.Assembly));

        if (Environment.GetEnvironmentVariable("UPDATE_PUBLIC_API_BASELINE") == "1")
        {
            File.WriteAllText(baselinePath, actual);
            Assert.Fail(
                "Public API baseline was regenerated. Re-run tests without UPDATE_PUBLIC_API_BASELINE=1.");
        }

        await Assert.That(File.Exists(baselinePath)).IsTrue().Because($"Public API baseline file not found: {baselinePath}");

        var expected = NormalizeLineEndings(File.ReadAllText(baselinePath));
        await Assert.That(actual).IsEqualTo(expected);
    }

    private static string GeneratePublicApiSnapshot(Assembly assembly)
    {
        var lines = new List<string>();
        var types = assembly.GetExportedTypes()
            .OrderBy(type => FormatTypeName(type), StringComparer.Ordinal)
            .ToArray();

        foreach (var type in types)
        {
            lines.Add($"T:{FormatTypeName(type)}");

            var members = type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(IsRelevantMember)
                .OrderBy(member => member.MemberType.ToString(), StringComparer.Ordinal)
                .ThenBy(member => member.Name, StringComparer.Ordinal)
                .ThenBy(FormatMemberSignature, StringComparer.Ordinal);

            foreach (var member in members)
            {
                lines.Add($"M:{member.MemberType}:{FormatMemberSignature(member)}");
            }
        }

        return string.Join('\n', lines) + '\n';
    }

    private static bool IsRelevantMember(MemberInfo member) => member switch
    {
        ConstructorInfo constructorInfo => constructorInfo.IsPublic,
        MethodInfo methodInfo => methodInfo.IsPublic && !methodInfo.IsSpecialName,
        PropertyInfo propertyInfo => propertyInfo.GetMethod?.IsPublic == true || propertyInfo.SetMethod?.IsPublic == true,
        FieldInfo fieldInfo => fieldInfo.IsPublic,
        EventInfo eventInfo => eventInfo.AddMethod?.IsPublic == true || eventInfo.RemoveMethod?.IsPublic == true,
        _ => false
    };

    private static string FormatMemberSignature(MemberInfo member)
    {
        return member switch
        {
            ConstructorInfo constructorInfo => $"{FormatTypeName(constructorInfo.DeclaringType!)}({FormatParameters(constructorInfo.GetParameters())})",
            MethodInfo methodInfo =>
                $"{FormatTypeName(methodInfo.ReturnType)} {methodInfo.Name}{FormatGenericArguments(methodInfo.GetGenericArguments())}({FormatParameters(methodInfo.GetParameters())})",
            PropertyInfo propertyInfo => $"{FormatTypeName(propertyInfo.PropertyType)} {propertyInfo.Name}{FormatIndexerParameters(propertyInfo)}",
            FieldInfo fieldInfo => $"{FormatTypeName(fieldInfo.FieldType)} {fieldInfo.Name}",
            EventInfo eventInfo => $"{FormatTypeName(eventInfo.EventHandlerType!)} {eventInfo.Name}",
            _ => member.Name
        };
    }

    private static string FormatIndexerParameters(PropertyInfo propertyInfo)
    {
        var indexParameters = propertyInfo.GetIndexParameters();
        if (indexParameters.Length == 0)
        {
            return string.Empty;
        }

        return $"[{FormatParameters(indexParameters)}]";
    }

    private static string FormatParameters(IReadOnlyList<ParameterInfo> parameters) =>
        string.Join(
            ", ",
            parameters.Select(parameter =>
            {
                var parameterType = parameter.ParameterType;
                if (parameterType.IsByRef)
                {
                    parameterType = parameterType.GetElementType()!;
                }

                var modifier = parameter.IsOut ? "out " : parameter.ParameterType.IsByRef ? "ref " : string.Empty;
                return $"{modifier}{FormatTypeName(parameterType)} {parameter.Name}";
            }));

    private static string FormatGenericArguments(IReadOnlyList<Type> genericArguments)
    {
        if (genericArguments.Count == 0)
        {
            return string.Empty;
        }

        return $"<{string.Join(", ", genericArguments.Select(FormatTypeName))}>";
    }

    private static string FormatTypeName(Type type)
    {
        if (type.IsGenericParameter)
        {
            return type.Name;
        }

        if (type.IsByRef)
        {
            return $"{FormatTypeName(type.GetElementType()!)}&";
        }

        if (type.IsArray)
        {
            return $"{FormatTypeName(type.GetElementType()!)}[]";
        }

        if (type.IsGenericType)
        {
            var genericTypeDefinition = type.GetGenericTypeDefinition();
            var baseName = genericTypeDefinition.FullName ?? genericTypeDefinition.Name;
            var tickIndex = baseName.IndexOf('`');
            if (tickIndex >= 0)
            {
                baseName = baseName[..tickIndex];
            }

            var arguments = type.GetGenericArguments();
            return $"{baseName.Replace('+', '.')}<{string.Join(", ", arguments.Select(FormatTypeName))}>";
        }

        return (type.FullName ?? type.Name).Replace('+', '.');
    }

    private static string GetBaselinePath(string baselineFile)
    {
        var projectDirectory = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));
        return Path.Combine(projectDirectory, "Contracts", baselineFile);
    }

    private static string NormalizeLineEndings(string value) => value.Replace("\r\n", "\n");
}
