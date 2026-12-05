using System.Linq;
using NUnit.Framework;

namespace AceLand.Injection.Tests.Editor
{
    /// <summary>
    /// Abstract base-chaining tests: an abstract base declares [Inject] members and emits an
    /// inject-only plan; concrete subclasses declare their own members. At runtime the injector
    /// walks the base chain base-first, serving each level by its generated plan when available
    /// and falling back to declared-only reflection otherwise. These tests guard that:
    ///   - both generated-plan and reflection paths produce identical results,
    ///   - multi-level chains inject every level exactly once,
    ///   - a level without a generated plan still injects via reflection,
    ///   - InjectionMetadata aggregates the whole chain without duplicates.
    /// </summary>
    public partial class AbstractBaseChainTests
    {
        public interface IServiceA { }
        public interface IServiceB { }
        public interface IServiceC { }

        public sealed class ServiceA : IServiceA { }
        public sealed class ServiceB : IServiceB { }
        public sealed class ServiceC : IServiceC { }

        // ---- single abstract base + concrete subclass (both partial → generated plans) ----

        public abstract partial class BaseOne
        {
            [Inject] public IServiceA A;
        }

        public sealed partial class DerivedOne : BaseOne
        {
            [Inject] public IServiceB B;
        }

        // ---- multi-level chain: Base -> Middle (abstract) -> Leaf (all partial) ----

        public abstract partial class ChainBase
        {
            [Inject] public IServiceA A;
        }

        public abstract partial class ChainMiddle : ChainBase
        {
            [Inject] public IServiceB B;
        }

        public sealed partial class ChainLeaf : ChainMiddle
        {
            [Inject] public IServiceC C;
        }

        // ---- mixed: non-partial abstract base with a private member (no generated plan → reflection),
        //      concrete partial subclass (generated plan) ----

        public abstract class NonPartialBase
        {
            [Inject] private IServiceA _a;
            public IServiceA BaseA => _a;
        }

        public sealed partial class MixedDerived : NonPartialBase
        {
            [Inject] public IServiceB B;
        }

        static IResolver Build()
        {
            var builder = new ContainerBuilder();
            builder.Register<ServiceA>(Lifetime.Singleton).As<IServiceA>();
            builder.Register<ServiceB>(Lifetime.Singleton).As<IServiceB>();
            builder.Register<ServiceC>(Lifetime.Singleton).As<IServiceC>();
            builder.Register<DerivedOne>(Lifetime.Transient);
            builder.Register<ChainLeaf>(Lifetime.Transient);
            builder.Register<MixedDerived>(Lifetime.Transient);
            return builder.Build();
        }

        [TearDown]
        public void TearDown() => Injector.UseGeneratedPlans = true;

        [Test]
        public void Base_And_Derived_Injected_Across_Paths([Values(true, false)] bool useGeneratedPlans)
        {
            Injector.UseGeneratedPlans = useGeneratedPlans;
            using var root = Build();

            var target = root.Resolve<DerivedOne>();

            Assert.IsNotNull(target.A, $"base member, useGeneratedPlans={useGeneratedPlans}");
            Assert.IsNotNull(target.B, $"derived member, useGeneratedPlans={useGeneratedPlans}");
        }

        [Test]
        public void MultiLevel_Chain_Injected_Across_Paths([Values(true, false)] bool useGeneratedPlans)
        {
            Injector.UseGeneratedPlans = useGeneratedPlans;
            using var root = Build();

            var target = root.Resolve<ChainLeaf>();

            Assert.IsNotNull(target.A, $"ChainBase.A, useGeneratedPlans={useGeneratedPlans}");
            Assert.IsNotNull(target.B, $"ChainMiddle.B, useGeneratedPlans={useGeneratedPlans}");
            Assert.IsNotNull(target.C, $"ChainLeaf.C, useGeneratedPlans={useGeneratedPlans}");
        }

        [Test]
        public void Mixed_Plan_And_Reflection_Levels_Injected([Values(true, false)] bool useGeneratedPlans)
        {
            Injector.UseGeneratedPlans = useGeneratedPlans;
            using var root = Build();

            var target = root.Resolve<MixedDerived>();

            Assert.IsNotNull(target.BaseA, $"non-partial base private member, useGeneratedPlans={useGeneratedPlans}");
            Assert.IsNotNull(target.B, $"derived member, useGeneratedPlans={useGeneratedPlans}");
        }

        [Test]
        public void InjectInto_Existing_Instance_Walks_Chain([Values(true, false)] bool useGeneratedPlans)
        {
            Injector.UseGeneratedPlans = useGeneratedPlans;
            using var root = Build();

            var target = new DerivedOne();
            root.Inject(target);

            Assert.IsNotNull(target.A, $"base member, useGeneratedPlans={useGeneratedPlans}");
            Assert.IsNotNull(target.B, $"derived member, useGeneratedPlans={useGeneratedPlans}");
        }

        [Test]
        public void Metadata_Aggregates_Chain_Without_Duplicates()
        {
            var deps = InjectionMetadata.GetDependencies(typeof(ChainLeaf));

            // Exactly three member dependencies (A, B, C) with no duplicates.
            var memberDeps = deps.Where(d => d.Kind is DependencyKind.Field or DependencyKind.Property).ToArray();
            Assert.AreEqual(3, memberDeps.Length, "expected A + B + C exactly once each");

            Assert.AreEqual(1, memberDeps.Count(d => d.ContractType == typeof(IServiceA)), "IServiceA once");
            Assert.AreEqual(1, memberDeps.Count(d => d.ContractType == typeof(IServiceB)), "IServiceB once");
            Assert.AreEqual(1, memberDeps.Count(d => d.ContractType == typeof(IServiceC)), "IServiceC once");

            // Base-first ordering: A (ChainBase) precedes B (ChainMiddle) precedes C (ChainLeaf).
            int ia = System.Array.FindIndex(memberDeps, d => d.ContractType == typeof(IServiceA));
            int ib = System.Array.FindIndex(memberDeps, d => d.ContractType == typeof(IServiceB));
            int ic = System.Array.FindIndex(memberDeps, d => d.ContractType == typeof(IServiceC));
            Assert.Less(ia, ib, "base before middle");
            Assert.Less(ib, ic, "middle before leaf");
        }
    }
}
