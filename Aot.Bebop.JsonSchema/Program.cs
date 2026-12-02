using System.Text.Json;
using Bebop.JsonSchema;

// Smoke test: exercises the library under Native AOT. Exits non-zero on any failure.
var failures = 0;

await Check("""
    {
      "$schema": "https://json-schema.org/draft/2020-12/schema",
      "type": "object",
      "required": ["name", "age"],
      "properties": {
        "name": { "type": "string", "minLength": 1, "pattern": "^[A-Z]" },
        "age": { "type": "integer", "minimum": 0 },
        "tags": { "type": "array", "uniqueItems": true, "items": { "type": "string" } },
        "home": { "$ref": "#/$defs/address" }
      },
      "propertyNames": { "maxLength": 10 },
      "dependentRequired": { "home": ["name"] },
      "unevaluatedProperties": false,
      "$defs": {
        "address": {
          "type": "object",
          "properties": { "zip": { "type": "string", "format": "uuid" } },
          "if": { "required": ["zip"] },
          "then": { "required": ["zip"] }
        }
      }
    }
    """,
    ("""{ "name": "Alice", "age": 30, "tags": ["a", "b"], "home": { "zip": "123e4567-e89b-12d3-a456-426614174000" } }""", true),
    ("""{ "name": "alice", "age": 30 }""", false),
    ("""{ "name": "Alice", "age": -1 }""", false),
    ("""{ "name": "Alice", "age": 1, "tags": ["a", "a"] }""", false),
    ("""{ "name": "Alice", "age": 1, "extra": true }""", false),
    ("""{ "name": "Alice", "age": 1, "averyveryverylongpropertyname": 1 }""", false));

await Check("""
    {
      "$schema": "https://json-schema.org/draft/2019-09/schema",
      "type": "object",
      "properties": { "n": { "type": "number", "multipleOf": 0.5, "exclusiveMaximum": 10 } },
      "oneOf": [ { "required": ["n"] }, { "required": ["m"] } ]
    }
    """,
    ("""{ "n": 2.5 }""", true),
    ("""{ "n": 2.3 }""", false),
    ("""{ "n": 11 }""", false),
    ("""{ "n": 1, "m": 1 }""", false));

if (failures == 0)
{
    Console.WriteLine("AOT smoke test passed.");
}

return failures == 0 ? 0 : 1;

async Task Check(string schemaJson, params (string Instance, bool Expected)[] cases)
{
    var schema = await JsonSchema.Create(schemaJson);
    await schema.Prepare();

    foreach (var (instance, expected) in cases)
    {
        using var doc = JsonDocument.Parse(instance);
        var errors = new ErrorCollection();
        var actual = await schema.Validate(doc, errors);
        if (actual != expected)
        {
            failures++;
            Console.Error.WriteLine($"FAIL: expected {expected}, got {actual} for {instance}");
        }
    }
}
