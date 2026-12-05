# Changelog

All notable changes to this project will be documented in this file.

---
# Release - published

## [1.0.11] - 2026-12-05
### Fixed
- The Source Generator no longer emits `ACEDI006` ("generic types are not code-generated") for generic types that carry no injection intent. Previously any generic type that merely declared an unrelated attribute (e.g. a `[System.Serializable] ClonableData<T>` POCO) triggered the info diagnostic, even though injection was never involved. `ACEDI006` is now only reported when the generic type is marked `[Injectable]` or declares `[Inject]`/component members or an `[Inject]` constructor — mirroring the `ACEDI005` fix in `1.0.6`. Generic types with genuine injection intent still fall back to reflection and continue to surface the info.

## [1.0.10] - 2026-12-05
### Fixed
- Suppressed a benign `CS0108` warning in consuming projects. With per-level plans, a subclass's generated nested `__AceLandInjector` hides its base's identically-named nested injector; this hiding is intentional, so generated injector files now emit `#pragma warning disable CS0108`.

## [1.0.9] - 2026-12-05
### Added
- Abstract base classes now participate in source-generated injection. Previously a type such as `abstract class Foo : MonoBehaviour { [Inject] IService _s; }` produced no injector plan, so its `[Inject]` members were silently skipped in concrete subclasses (unless re-declared). The generator now emits an inject-only plan for abstract bases (no constructor; `CanCreateInstance` is `false`), and each level of a type hierarchy gets its own plan from its **declared** members only.
### Changed
- Injection is now applied along the **base chain, base-first**. At runtime the injector walks from the root base down to the concrete type; each level is served by its own generated plan when available and otherwise falls back to **declared-only reflection**. This preserves true zero-reflection for hierarchies where every level is a generated (partial) plan, while mixed hierarchies (e.g. a non-`partial` base with private `[Inject]` members) still inject correctly via per-level reflection. No member is injected twice.
- `InjectionMetadata.GetDependencies` now aggregates dependencies along the whole base chain (base-first, each member reported exactly once), matching the new runtime behaviour. Only the concrete leaf type contributes constructor dependencies.
- To get a fully generated (zero-reflection) plan, abstract bases and their subclasses that declare private/protected `[Inject]` members must be marked `partial`; otherwise that level falls back to reflection (diagnostic `ACEDI005`).

## [1.0.8] - 2026-12-05
### Fixed
- Build-time / prefab validation now mirrors the runtime `[Parent]`/`[Child]` lookup semantics. The validator previously used `GetComponentInParent(type)` (ignoring `IncludeInactive` and always including self), which disagreed with the runtime resolver and produced both false positives and false negatives:
  - **False positive:** a component on an inactive child (e.g. a `[Parent] RectTransform` under a Canvas) that injects fine at runtime (`IncludeInactive` defaults to `true`) was wrongly reported as `[Parent] found no RectTransform`.
  - **False negative:** because `GetComponentInParent` includes the owning GameObject, a dependency that could only resolve to self passed validation but threw at runtime, since `[Parent]`/`[Child]` default to `IncludeSelf = false`.
  `InjectionValidator.ComponentPresent` now honours each dependency's `IncludeInactive`/`IncludeSelf` flags and excludes the owner's own transform when `IncludeSelf` is `false`, matching `ComponentResolver.FindSingle` exactly.
### Changed
- Bumped `com.aceland.injection.abstractions` dependency to `1.0.3` (adds the `IncludeInactive`/`IncludeSelf` flags on `InjectDependency` used by the validator).

## [1.0.7] - 2026-12-01
- update dependencies version

## [1.0.6] - 2026-12-01
### Fixed
- The Source Generator no longer emits `ACEDI005` ("mark the type 'partial'") for plain data classes that merely declare a private or parameterized constructor without any injection intent. A constructor is now only treated as an injection target when it carries `[Inject]`, the type is marked `[Injectable]`, or the type has other `[Inject]`/component members. This stops false warnings on unrelated third-party scripts (e.g. `[System.Serializable]` POCOs).
- DI-registered services with a private constructor (e.g. `ScoreService`) no longer trigger the IDE inspection "Class is never instantiated" / "Class cannot be instantiated". Added a new `[Service]` marker attribute (in `AceLand.Injection` abstractions) and decorated both `[Service]` and the existing `[Injectable]` with JetBrains `[MeansImplicitUse(InstantiatedNoFixedConstructorSignature, WithMembers)]`; applying either attribute to a service class tells ReSharper/Rider the type and its members are instantiated by the container. As an additional safeguard for source (non-compiled) usage, the implementation type parameters of `Register<TImpl>` / `Register<TContract, TImpl>` / `AddEntryPoint<T>` / `RegisterIfMissing<...>` in `ContainerBuilderExtensions` are also annotated with `[MeansImplicitUse]`. Users no longer need to add `[UsedImplicitly]`/`[Preserve]` manually.

## [1.0.5] - 2026-11-23
### Added
- Added script icon to `InjectionScope` and `MonoInstaller`.

## [1.0.4] - 2026-11-22
### Added
- `[Parent]` and `[Child]` now expose an `IncludeSelf` option (default `false`). By default these lookups only search ancestors / descendants and no longer return a component on the owning GameObject; set `IncludeSelf = true` to restore the previous "includes self" behaviour.
### Changed
- **Breaking:** `[Parent]`/`[Child]` default behaviour changed from "includes self" to "excludes self". Members that relied on resolving a component on the same GameObject must now add `IncludeSelf = true` (or switch to `[Self]`).

## [1.0.3] - 2026-09-26
### Fixed
- Suppressed compiler warning CS0436 in the generated injector module. The Source Generator's `ModuleInitializerAttribute` polyfill could shadow an identically-named type from a referenced assembly; the benign shadowing is now silenced with a `#pragma warning disable CS0436` in the generated file.

## [1.0.2] - 2026-09-24
### Modified
- Rearrange Tools menu

## [1.0.1] - 2026-09-16
### Modified
- Licensing is now an OPTIONAL dependency. Installing AceLand Injection no longer force-installs AceLand Licensing. The runtime and builds are unaffected as always; the paid Editor tools (dependency graph, validation, diagnostics) simply stay disabled and show a one-click install prompt until AceLand Licensing is present.
- When AceLand Licensing is installed, the Editor tools automatically restore their full license flow — no manual setup required.

## [1.0.0] - 2026-09-07
### Added
- Open Core & Paid Editor Tools model: the runtime container, Source Generator, and Abstractions stay free & open source forever; only the development-time Editor tools (dependency graph, validation, diagnostics) require a paid AceLand Injection license.
- Editor licensing flow (subscription and one-time perpetual purchase) with offline signed-token verification, machine-id seat binding, and a reusable license window.
- "Buy Once" button alongside the existing subscription button on all entitlement-gated Editor windows.
### Notes
- First stable (non-experimental) release. Runtime and builds are never gated.

---
# Exp - published

## [0.3.3] - 2026-08-26
### Modified
- code optimized
- [Graph] separate columns of installers and registers, add linked curve to show relationship 

## [0.3.2] - 2026-08-25
### Added
- [Graph] show issue on missing Lifetime Scope

## [0.3.1] - 2026-08-25
### Modified
- [ACEDI005] compiler warning on [Inject] private member without `partial` keyword

## [0.3.0] - 2026-08-24
### Added
- Editor Tester for internal test. Not user-concern item.
### Fixed
- [Source Generator] cold initial cost
- [Source Generator] Emitter dead code
- [Source Generator] support lower version of Unity (2022.3 or later)

--- 
# Beta - published

## [0.2.2] - 2026-08-14
- [Graph] fixed open script fail on script is not in same filename
- [Sample] added sample to learn 

## [0.2.1] - 2026-08-13
- fixed graph issues
- add installer to graph

## [0.2.0] - 2026-08-13
- beta published

---
# Dev - unpublished

## [0.1.1] - 2026-08-12
dev optimize and bug fix

## [0.1.0] - 2026-08-11
Repo created, project in dev level, not published.   
For detail please visit and bookmark our [GitBook](https://aceland-workshop.gitbook.io/aceland-unity-packages/)
