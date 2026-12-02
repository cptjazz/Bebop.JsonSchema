using System.Buffers;
using System.Runtime.InteropServices;

namespace Bebop.JsonSchema.Assertions.Object;

[DebuggerDisplay("{DebuggerDisplay,nq}")]
internal sealed class PropertyNamesAssertion(JsonSchema schema) : Assertion
{
    public override async ValueTask<bool> Assert(Token element, EvaluationState evaluationState, ErrorCollection errorCollection)
    {
        JsonElement el = element.Element;
        if (el.ValueKind != JsonValueKind.Object)
        {
            // Non-objects shall be ignored
            return true;
        }

        var isValid = true;

        foreach (var property in el.EnumerateObject())
        {
            var p = _NameToElement(property);


            if (!await schema.Validate(element.Subitem(in p, property.Name), evaluationState, errorCollection).ConfigureAwait(false))
            {
                _AddError(element, errorCollection, property);
                isValid = false;
            }
        }

        return isValid;

        static void _AddError(in Token e, ErrorCollection ec, in JsonProperty p)
        {
            ec.AddError($"Property name '{p.Name}' does not match the schema.", e);
        }
    }

    private const int StackAllocThreshold = 1024;

    private static JsonElement _NameToElement(in JsonProperty property)
    {
#if NET9_0_OR_GREATER
        var name = JsonMarshal.GetRawUtf8PropertyName(property);
        return name.Length < StackAllocThreshold
            ? _ParseFast(name)
            : _ParseRented(name);
#else
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStringValue(property.Name);
        }

        return JsonElement.Parse(buffer.WrittenSpan);
#endif
    }

#if NET9_0_OR_GREATER
    private static JsonElement _ParseFast(ReadOnlySpan<byte> name)
    {
        Span<byte> buffer = stackalloc byte[name.Length + 2];
        buffer[0] = (byte)'"';
        name.CopyTo(buffer[1..]);
        buffer[^1] = (byte)'"';
        return JsonElement.Parse(buffer);
    }

    private static JsonElement _ParseRented(ReadOnlySpan<byte> name)
    {
        using var rental = Pool.RentArray<byte>(name.Length + 2);
        rental.Add((byte)'"');
        foreach (var b in name)
        {
            rental.Add(b);
        }

        rental.Add((byte)'"');
        return JsonElement.Parse(rental.AsSpan());
    }
#endif

    public override ValueTask PrepareImpl()
    {
        return schema.Prepare();
    }

    [ExcludeFromCodeCoverage]
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string DebuggerDisplay => "propertyNames";
}
