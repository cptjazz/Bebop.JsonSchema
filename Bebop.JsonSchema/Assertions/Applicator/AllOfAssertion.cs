namespace Bebop.JsonSchema.Assertions.Applicator;

[DebuggerDisplay("{DebuggerDisplay,nq}")]
internal sealed class AllOfAssertion(JsonSchema[] schemas) : Assertion
{
    public override async ValueTask<bool> Assert(Token element, EvaluationState evaluationState, ErrorCollection errorCollection)
    {
        var isValid = true;
        using var absorptionList = Pool.RentArray<EvaluationState>(schemas.Length);

        foreach (var schema in schemas)
        {
            var es = evaluationState.New();
            if (!await schema.Validate(element, es, errorCollection).ConfigureAwait(false))
            {
                errorCollection.AddError("Element does not match all schemas in 'allOf' assertion.", element);
                isValid = false;
            }
            else
            {
                absorptionList.Add(es);
            }
        }

        foreach (var es in absorptionList.AsReadOnlySpan())
        {
            evaluationState.Absorb(es);
        }

        return isValid;
    }

    public override async ValueTask PrepareImpl()
    {
        await SyncContext.Drop();
        
        foreach (var schema in schemas)
        {
            await schema.Prepare();
        }
    }

    [ExcludeFromCodeCoverage]
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string DebuggerDisplay => $"allOf ({schemas.Length} schemas)";
}
