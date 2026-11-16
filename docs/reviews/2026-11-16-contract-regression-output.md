# Contract regressions and final verification

16 November 2026. Red regression output was captured before production fixes. Fixes and independent
re-review followed. These results concern contracts/scaffold integration, not a completed real store.

````powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ContractGapRegressionTests"
````

Exit code: 1.

```text
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
[xUnit.net 00:00:00.20]     Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "envelope") [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "payload") [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "canonical") [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "serialize") [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: TurnEnded, payload: "{\"Interaction\":{\"id\":\"words-1\",\"author\":\""···) [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: InputAnswered, payload: "{\"Decision\":{\"key\":\"import.checkpoint\"},\"Re"···) [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: SettingsChanged, payload: "{\"Decision\":{\"key\":\"import.checkpoint\"},\"Re"···) [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: CheckRecorded, payload: "{\"Check\":{\"id\":\"check-1\",\"passed\":false,\""···) [FAIL]
[xUnit.net 00:00:00.21]     Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: InputNeeded, payload: "{\"Decision\":{\"key\":\"import.checkpoint\"},\"Re"···) [FAIL]
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "envelope") [10 ms]
  Error Message:
   Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(Constellate.Contracts.MindStoreException)
Actual:   typeof(System.Text.Json.JsonException)
---- System.Text.Json.JsonException : Duplicate JSON properties are not accepted.
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(String entryPoint) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 103
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)
----- Inner Stack Trace -----
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 117
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 123
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 118
   at Constellate.Contracts.SceneEventValidation.ValidateEnvelope(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 20
   at Constellate.Contracts.Tests.ContractGapRegressionTests.<>c__DisplayClass11_0.<DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput>b__0() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 107
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "payload") [1 ms]
  Error Message:
   Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(Constellate.Contracts.MindStoreException)
Actual:   typeof(System.Text.Json.JsonException)
---- System.Text.Json.JsonException : Duplicate JSON properties are not accepted.
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(String entryPoint) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 103
   at InvokeStub_ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
----- Inner Stack Trace -----
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 117
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 123
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 118
   at Constellate.Contracts.SceneEventValidation.ValidateEnvelope(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 20
   at Constellate.Contracts.SceneEventValidation.ValidatePayload(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 26
   at Constellate.Contracts.Tests.ContractGapRegressionTests.<>c__DisplayClass11_0.<DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput>b__0() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 108
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "canonical") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(Constellate.Contracts.MindStoreException)
Actual:   typeof(System.Text.Json.JsonException)
---- System.Text.Json.JsonException : Duplicate JSON properties are not accepted.
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(String entryPoint) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 103
   at InvokeStub_ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
----- Inner Stack Trace -----
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 117
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 123
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 118
   at Constellate.Contracts.SceneEventValidation.ValidateEnvelope(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 20
   at Constellate.Contracts.SceneEventJson.CanonicalContent(SceneEvent observed, Observed normalizedHow) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 49
   at Constellate.Contracts.Tests.ContractGapRegressionTests.<>c__DisplayClass11_0.<DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput>b__0() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 110
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(entryPoint: "serialize") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(Constellate.Contracts.MindStoreException)
Actual:   typeof(System.Text.Json.JsonException)
---- System.Text.Json.JsonException : Duplicate JSON properties are not accepted.
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(String entryPoint) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 103
   at InvokeStub_ContractGapRegressionTests.DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
----- Inner Stack Trace -----
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 117
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 123
   at Constellate.Contracts.SceneEventJson.RejectDuplicateProperties(JsonElement value) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 118
   at Constellate.Contracts.SceneEventValidation.ValidateEnvelope(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 20
   at Constellate.Contracts.SceneEventJson.Serialize(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventJson.cs:line 37
   at Constellate.Contracts.Tests.ContractGapRegressionTests.<>c__DisplayClass11_0.<DirectContractHelpersNormalizeDuplicatePropertiesToInvalidInput>b__0() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 109
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: TurnEnded, payload: "{\"Interaction\":{\"id\":\"words-1\",\"author\":\""···) [1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(SceneKind kind, String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 31
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: InputAnswered, payload: "{\"Decision\":{\"key\":\"import.checkpoint\"},\"Re"···) [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(SceneKind kind, String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 31
   at InvokeStub_ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithFewArgs(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: SettingsChanged, payload: "{\"Decision\":{\"key\":\"import.checkpoint\"},\"Re"···) [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(SceneKind kind, String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 31
   at InvokeStub_ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithFewArgs(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: CheckRecorded, payload: "{\"Check\":{\"id\":\"check-1\",\"passed\":false,\""···) [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(SceneKind kind, String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 31
   at InvokeStub_ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithFewArgs(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(kind: InputNeeded, payload: "{\"Decision\":{\"key\":\"import.checkpoint\"},\"Re"···) [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(SceneKind kind, String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 31
   at InvokeStub_ContractGapRegressionTests.PrimaryPayloadTimestampMustEqualTheEnvelopeInstant(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithFewArgs(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.OnlyAgentInferredBootstrapMayOmitItsProposedDefaultState [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.RecallHasItsOwnBoundedHookDeliveryPayload [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(state: "superseded") [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(state: null) [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(state: "proposed") [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.SessionRoleCanRemainUnreported(payload: "{\"role\":null}") [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.SessionRoleCanRemainUnreported(payload: "{}") [FAIL]
[xUnit.net 00:00:00.24]     Constellate.Contracts.Tests.ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(basis: "sent by you") [FAIL]
[xUnit.net 00:00:00.25]     Constellate.Contracts.Tests.ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(basis: "hook returned") [FAIL]
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.OnlyAgentInferredBootstrapMayOmitItsProposedDefaultState [5 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.OnlyAgentInferredBootstrapMayOmitItsProposedDefaultState() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 135
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.RecallHasItsOwnBoundedHookDeliveryPayload [18 ms]
  Error Message:
   Assert.True() Failure
Expected: True
Actual:   False
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.RecallHasItsOwnBoundedHookDeliveryPayload() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 61
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(state: "superseded") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(String state) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 124
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(state: null) [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(String state) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 124
   at InvokeStub_ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(state: "proposed") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(String state) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 124
   at InvokeStub_ContractGapRegressionTests.UserStatedBootstrapMustExplicitlyBeApproved(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.SessionRoleCanRemainUnreported(payload: "{\"role\":null}") [< 1 ms]
  Error Message:
   Constellate.Contracts.MindStoreException : A text payload member is required.
  Stack Trace:
     at Constellate.Contracts.SceneEventValidation.Invalid(String message) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 278
   at Constellate.Contracts.SceneEventValidation.Text(JsonElement value, String name, Int32 maximum) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 243
   at Constellate.Contracts.SceneEventValidation.Identifier(JsonElement value, String name) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 228
   at Constellate.Contracts.SceneEventValidation.ValidatePayload(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 58
   at Constellate.Contracts.Tests.ContractGapRegressionTests.SessionRoleCanRemainUnreported(String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 90
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.SessionRoleCanRemainUnreported(payload: "{}") [< 1 ms]
  Error Message:
   Constellate.Contracts.MindStoreException : A required payload member is absent.
  Stack Trace:
     at Constellate.Contracts.SceneEventValidation.Invalid(String message) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 278
   at Constellate.Contracts.SceneEventValidation.Object(JsonElement value, String[] required, String[] optional) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 215
   at Constellate.Contracts.SceneEventValidation.ValidatePayload(SceneEvent observed) in C:\git\joslat\Constellate\src\Constellate.Contracts\SceneEventValidation.cs:line 57
   at Constellate.Contracts.Tests.ContractGapRegressionTests.SessionRoleCanRemainUnreported(String payload) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 90
   at InvokeStub_ContractGapRegressionTests.SessionRoleCanRemainUnreported(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(basis: "sent by you") [1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(String basis) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 54
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(basis: "hook returned") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(String basis) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 54
   at InvokeStub_ContractGapRegressionTests.ReadDecisionDeliveryCannotClaimAnotherDeliveryBasis(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
[xUnit.net 00:00:00.25]     Constellate.Contracts.Tests.ContractGapRegressionTests.ApprovalMayUseEarlierCapturedWordsButNeverFutureWords [FAIL]
[xUnit.net 00:00:00.25]     Constellate.Contracts.Tests.ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(member: "missing") [FAIL]
[xUnit.net 00:00:00.25]     Constellate.Contracts.Tests.ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(member: "faultRow") [FAIL]
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.ApprovalMayUseEarlierCapturedWordsButNeverFutureWords [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.ApprovalMayUseEarlierCapturedWordsButNeverFutureWords() in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 41
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(member: "missing") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(String member) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 79
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)
  Failed Constellate.Contracts.Tests.ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(member: "faultRow") [< 1 ms]
  Error Message:
   Assert.Throws() Failure: No exception was thrown
Expected: typeof(Constellate.Contracts.MindStoreException)
  Stack Trace:
     at Constellate.Contracts.Tests.ContractGapRegressionTests.Invalid(Action action) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 157
   at Constellate.Contracts.Tests.ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(String member) in C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\ContractGapRegressionTests.cs:line 79
   at InvokeStub_ContractGapRegressionTests.RowIdentifiersCannotExceedTheInt32Domain(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)

Failed!  - Failed:    21, Passed:     0, Skipped:     0, Total:    21, Duration: 80 ms - Constellate.Contracts.Tests.dll (net10.0)
```

````powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore
````

Exit code: 0.

```text
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:    54, Skipped:     0, Total:    54, Duration: 109 ms - Constellate.Contracts.Tests.dll (net10.0)
```

````powershell
dotnet build Constellate.slnx -c Release --no-restore
````

Exit code: 0.

```text
  Constellate.Contracts -> C:\git\joslat\Constellate\src\Constellate.Contracts\bin\Release\net10.0\Constellate.Contracts.dll
  Constellate.App -> C:\git\joslat\Constellate\src\Constellate.App\bin\Release\net10.0\Constellate.App.dll
  Constellate.Checks -> C:\git\joslat\Constellate\src\Constellate.Checks\bin\Release\net10.0\Constellate.Checks.dll
  Constellate.Budget -> C:\git\joslat\Constellate\src\Constellate.Budget\bin\Release\net10.0\Constellate.Budget.dll
  Constellate.Mind -> C:\git\joslat\Constellate\src\Constellate.Mind\bin\Release\net10.0\Constellate.Mind.dll
  Constellate.Recorder.Hooks -> C:\git\joslat\Constellate\src\Constellate.Recorder.Hooks\bin\Release\net10.0\Constellate.Recorder.Hooks.dll
  Constellate.Mind.Host -> C:\git\joslat\Constellate\src\Constellate.Mind.Host\bin\Release\net10.0\Constellate.Mind.Host.dll
  Constellate.Recorder.Ahp -> C:\git\joslat\Constellate\src\Constellate.Recorder.Ahp\bin\Release\net10.0\Constellate.Recorder.Ahp.dll
  Constellate.Memory -> C:\git\joslat\Constellate\src\Constellate.Memory\bin\Release\net10.0\Constellate.Memory.dll
  Constellate.Checks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll
  Constellate.Store.Relate -> C:\git\joslat\Constellate\src\Constellate.Store.Relate\bin\Release\net10.0\Constellate.Store.Relate.dll
  Constellate.Contracts.Tests -> C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll
  Constellate.Recorder.Hooks.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll
  Constellate.Mind.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll
  Constellate.App.Tests -> C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll
  Constellate.Recorder.Ahp.Tests -> C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll
  Constellate.Mind.Host.Tests -> C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll
  Constellate.Budget.Tests -> C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll
  Constellate.Memory.Tests -> C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll
  Constellate.Store.Relate.Tests -> C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:04.62
```

````powershell
dotnet test Constellate.slnx -c Release --no-build
````

Exit code: 0.

```text
Test run for C:\git\joslat\Constellate\tests\Constellate.App.Tests\bin\Release\net10.0\Constellate.App.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Hooks.Tests\bin\Release\net10.0\Constellate.Recorder.Hooks.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Recorder.Ahp.Tests\bin\Release\net10.0\Constellate.Recorder.Ahp.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Budget.Tests\bin\Release\net10.0\Constellate.Budget.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Tests\bin\Release\net10.0\Constellate.Mind.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Contracts.Tests\bin\Release\net10.0\Constellate.Contracts.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Mind.Host.Tests\bin\Release\net10.0\Constellate.Mind.Host.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Memory.Tests\bin\Release\net10.0\Constellate.Memory.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Store.Relate.Tests\bin\Release\net10.0\Constellate.Store.Relate.Tests.dll (.NETCoreApp,Version=v10.0)
Test run for C:\git\joslat\Constellate\tests\Constellate.Checks.Tests\bin\Release\net10.0\Constellate.Checks.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.
[xUnit.net 00:00:00.27]     Constellate.Store.Relate.Tests.CheckpointStoryTests.ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries [SKIP]



Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 15 ms - Constellate.Recorder.Ahp.Tests.dll (net10.0)


Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 40 msPassed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 27 ms - Constellate.App.Tests.dll (net10.0)
 - Constellate.Budget.Tests.dll (net10.0)
Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 22 msPassed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 13 ms - Constellate.Recorder.Hooks.Tests.dll (net10.0)
 - Constellate.Mind.Host.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 14 ms - Constellate.Mind.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 22 ms - Constellate.Memory.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 12 ms - Constellate.Checks.Tests.dll (net10.0)
  Skipped Constellate.Store.Relate.Tests.CheckpointStoryTests.ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries [1 ms]

Passed!  - Failed:     0, Passed:     1, Skipped:     1, Total:     2, Duration: 29 ms - Constellate.Store.Relate.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:    54, Skipped:     0, Total:    54, Duration: 158 ms - Constellate.Contracts.Tests.dll (net10.0)
```

## Not run

The real-store replay acceptance remains skipped because track A is not yet implemented. No live
harness, app visual acceptance, macOS/Linux run or reference-project execution ran in these checks.
