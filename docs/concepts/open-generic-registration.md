# Open generic registration (and why typeof)

## What it is
Registering a generic interface-to-implementation mapping ONCE for ALL type arguments, e.g.
"for any `IDomainValidator<T>`, use `FluentValidationAdapter<T>`". This is an "open generic"
registration (the `T` is left unbound).

## Why typeof(X<>) — a language limitation
There are two ways to register in .NET DI:
```csharp
// Generic form: type args must be CLOSED (T is known at compile time)
services.AddScoped<IValidator<DocumentUploadRequest>, DocumentUploadRequestValidator>();

// Type form: accepts OPEN generics (T left unbound), resolved at runtime
services.AddScoped(typeof(IDomainValidator<>), typeof(FluentValidationAdapter<>));
```
You CANNOT write the open form with angle brackets as a method type argument:
```csharp
services.AddScoped<IDomainValidator<>, FluentValidationAdapter<>>();  // does NOT compile
```
C# only allows the empty `<>` (an "unbound generic type") inside `typeof(...)`. So to talk about an
open generic at all, you must go through `typeof`, and use the `AddScoped(Type, Type)` overload that
accepts `Type` objects. It's purely a syntax limitation: `<>` isn't valid as a method's generic
argument, but it IS valid inside `typeof`.

## Closed vs open — when each
- **Closed** (`T` is known): normal form. `AddScoped<Foo<Bar>, FooImpl<Bar>>()`.
- **Open** (`<>`, any `T`): must use `typeof`. `AddScoped(typeof(Foo<>), typeof(FooImpl<>))`.

## Why register OPEN instead of one-per-type
You could register closed for each type:
```csharp
services.AddScoped<IDomainValidator<DocumentUploadRequest>, FluentValidationAdapter<DocumentUploadRequest>>();
```
But then every new validated type needs its own line. The open registration covers ALL `T` at once:
add a new validator later and `IDomainValidator<NewType>` resolves automatically, no DI change. More
scalable.

## In our project
The validation chain has three links:
1. `IDomainValidator<>` -> `FluentValidationAdapter<>` (OPEN generic, via typeof) — our domain
   abstraction resolves to the generic FluentValidation bridge for any T.
2. `IValidator<DocumentUploadRequest>` -> `DocumentUploadRequestValidator` (CLOSED, normal form) —
   the concrete FluentValidation rules the adapter needs.
3. `DocumentIngestionService` asks for `IDomainValidator<DocumentUploadRequest>`; the container
   resolves it via link 1, whose adapter needs link 2 — the chain assembles itself.

## Gotchas
- The open-generic interface and implementation must have the SAME arity (one `T` each here).
- Only the OPEN registration needs `typeof`; closed registrations use the normal generic form.
