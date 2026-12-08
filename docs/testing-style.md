# Test style

For test design, readability and preparation, follow common AGENTS or the [bundled rules](ai-instructions/common.md#test-design-and-setup).

## CSharp conventions

Read this fallback only if you are not already using the installed C# test-style guide. Confirm the adopted libraries in the [project supplement](ai-instructions/csharp.md#project-supplement).

### When to name a value

Default to `var` for locals and exception-check lambdas. Use concrete types for fields, public signatures, lambdas without an inferable type, API examples demonstrating the type itself, or where inference seriously obscures intent. Select an appropriate delegate type when return or async semantics matter.

Use a temporary to share a repeated value or test subject, evaluate/enumerate or assert an exception once, name an independent concept, or inspect an intermediate result during debugging. Avoid generic `actual`, `result`, `value` or `expected` names that add nothing. Keep long expressions readable.

```csharp
tested.Value.Should().Be(expected);

var rows = tested.ToArray();
rows.Select(it => it.Id).Should().Equal(1, 2, 3);
rows.Select(it => it.Name).Should().Equal("a", "b", "c");
```

These examples illustrate style without assuming the specific types or APIs exist.

Prefer a name for the role. For the subject, use `tested` for a local/field if a different name would just repeat the type or be generic. Use `Tested` for a default subject held in a property. Preserve names for the comparison object, before/after states or dependencies. Avoid abstractions created solely for naming. Use Japanese identifiers when they clarify the specification.

### Setup and data

Prepare class-wide assumptions and subjects shared by many tests in the constructor using concretely typed readonly fields. Keep one-test values local by default. Follow the common AGENTS rules for test design and setup when extracting preparation. Avoid fields or constants introduced solely to share setup.

Inline short self-explanatory expected values. Name opaque samples such as long GUIDs or timestamps. Extract an expected value for reuse, excessive inline length, independent meaning or useful separate debugging.

### Fluent assertions

Verify the API in the adopted library and version. Normally keep `Should()` and its final assertion on one line so the English predicate reads as one phrase. Keep short properties, `Which` and `ToString()` together when clear. Wrap long expected values inside the arguments.

To check multiple exception properties, run the exception assertion once and keep the assertion result. Assert each property through `Which` directly.

```csharp
var action = () => tested.Execute();
var thrown = action.Should().Throw<ArgumentException>();
thrown.Which.ParamName.Should().Be("value");
thrown.Which.Message.Should().Contain("value");
```

Use `NotBeNull()` when a nullable value's non-nullness is part of the specification. After an assertion recognized by the installed version's nullability analysis, avoid `!`, `?? throw` or `Which` merely to reuse the value. Avoid extra asserts for compiler guarantees.

Preserve what is verified, test names, Skip state and reason, enumeration counts and evaluation timing when reorganizing. Judge whether the behavior under test is legible, independent of naming language or variable count.
