# bam.generators

Handlebars-based code generation for the Bam Framework — DAOs, service clients, UX sites, and service decorators.

## Overview

`bam.generators` is the templating engine behind the framework's code-generation tools. Its core project wraps [Handlebars.Net](https://github.com/Handlebars-Net/Handlebars.Net) with a set of embedded `.hbs` templates (`Class`, `Collection`, `Dto`, `SchemaRepository`, `Wrapper`, `QueryClass`, foreign-key/xref property partials, and more) and the machinery to render them against a schema: `HandlebarsSchemaRepositoryGenerator`, `HandlebarsWrapperGenerator`, `HandlebarsCSharpDaoCodeWriter`, and the `DaoRepoGenerationConfig` type that drives generation from a YAML config. This is the engine `bamdb` invokes to turn POCO types into DAO source.

Three sibling projects extend the same template-driven approach to other generation targets:
- **`bam.generators.client`** generates strongly-typed service client code from a `bam.protocol`/`bam.server` service definition (`BamServiceClientGenerator`, `BamServiceClientModel`, `ServiceClientCodeWriter`).
- **`bam.generators.typescript`** generates TypeScript declarations from C# contract types (records to readonly interfaces, enums to string unions, typed ids to branded strings), deterministically, so a consumer's CI can fail on drift (`TypeScriptContractGenerator`, `HandlebarsTypeScriptCodeWriter`). See its [README](bam.generators.typescript/README.md).
- **`bam.generators.ux`** generates UX site scaffolding — pages, navigation, themes, and color palettes — from a `UxGenerationConfig` (`UxSiteGenerator`, `HandlebarsUxSiteWriter`, `ColorPaletteGenerator`).
- **`bam.generators.decorators`** generates strongly-typed decorators for service interfaces: wrap a service registered in a `ServiceRegistry` and run handlers at the start, end and failure of its methods (`DecoratorGenerator`, the `ServiceRegistry` extensions). `WithoutRegistryExtensions()` generates output for hosts on another container. See its [README](bam.generators.decorators/README.md).
- **`bam.generators.decorators.runtime`** is the runtime those decorators run on (`Decorator<I, T>`, contexts, handler stores, `IDecoratorLogger`). It targets `netstandard2.0` and `net10.0` with no Bam dependency, and ships as the `BamToolkit.Generators.Decorators.Runtime` package so .NET Framework applications can link generated decorators. See its [README](bam.generators.decorators.runtime/README.md).

## Key Classes

| Class | Description |
|---|---|
| `HandlebarsSchemaRepositoryGenerator` | Renders a complete schema repository (DAO classes, collections, query classes) from an in-memory schema model. |
| `HandlebarsWrapperGenerator` | Generates wrapper classes over generated DAOs. |
| `DaoRepoGenerationConfig` | YAML-driven configuration for a DAO generation run (source assembly/namespace, target namespace, output directory). |
| `HandlebarsTemplateSet` / `HandlebarsEmbeddedResources` | Loads the embedded `.hbs` templates by name. |
| `BamServiceClientGenerator` (client) | Generates a strongly-typed client for a Bam protocol service. |
| `UxSiteGenerator` (ux) | Generates a UX site's pages/navigation/theme from a `UxGenerationConfig`. |
| `DecoratorGenerator` (decorators) | Generates a typed decorator and its subscription extension methods for a service interface, from an interface and implementation pair or from the interface alone. |
| `Decorator<I, T>` (decorators.runtime) | The base a generated decorator extends; runs the subscribed handlers around every call. `netstandard2.0`, no Bam dependency. |
| `DecoratorFactory` (decorators.runtime) | Creates generated decorators for hosts on another container, sharing handlers per service pair; `GeneratedDecorators` finds them among the loaded assemblies. |
| `CSharpTypeName` | Renders fully-qualified, nullable-annotated C# type names for reflection-driven generators. |

## Dependencies

**Package References:** `Handlebars.Net`.

**Core project references:** `bam.application`, `bam.base`, `bam.configuration`, `bam.data.repositories`, `bam.data.schema`, `bam.data` (and its provider projects: config, firebird, mssql, mysql, oracle, postgres), `bam.logging`.

**Target Framework:** net10.0.

## Running Tests

```bash
dotnet run --project bam.generators.tests/bam.generators.tests.csproj -- --ut
dotnet run --project bam.generators.client.tests/bam.generators.client.tests.csproj -- --ut
dotnet run --project bam.generators.ux.tests/bam.generators.ux.tests.csproj -- --ut
dotnet run --project bam.generators.typescript.tests/bam.generators.typescript.tests.csproj -- --ut
```
