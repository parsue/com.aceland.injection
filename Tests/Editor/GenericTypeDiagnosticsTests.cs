using System;
using NUnit.Framework;

namespace AceLand.Injection.Tests.Editor
{
    /// <summary>
    /// Regression guard for the ACEDI006 behaviour on generic types.
    ///
    /// Generic types always fall back to reflection (the source generator never emits a plan
    /// for an open generic). The generator must only surface the ACEDI006 info when the generic
    /// type carries genuine injection intent. A plain generic data class that merely declares an
    /// unrelated attribute (e.g. [Serializable]) must stay silent — mirroring the ACEDI005 fix.
    ///
    /// Diagnostics are produced at compile time, so their presence/absence cannot be asserted
    /// from NUnit. These types therefore act as compile-time samples:
    ///   - <see cref="SilentClonableData{T}"/> must compile without any ACEDI006 noise;
    ///   - <see cref="InjectingGeneric{T}"/> keeps injection working through reflection fallback.
    /// The runtime test below pins the reflection fallback for the injecting generic.
    /// </summary>
    public class GenericTypeDiagnosticsTests
    {
        public interface IService { }
        public sealed class Service : IService { }

        // ---- generic POCO with no injection intent: must NOT produce ACEDI006 ----
        [Serializable]
        internal abstract class SilentClonableData<T> where T : class
        {
            public abstract T Clone();
        }

        // concrete sample so the generic base above is actually used by the compiler
        [Serializable]
        internal sealed class SilentPayload : SilentClonableData<SilentPayload>
        {
            public int Value;
            public override SilentPayload Clone() => new() { Value = Value };
        }

        // ---- generic type WITH injection intent: ACEDI006 info is expected; still injects ----
        internal sealed class InjectingGeneric<T>
        {
            [Inject] public IService Service;
        }

        [TearDown]
        public void TearDown() => Injector.UseGeneratedPlans = true;

        [Test]
        public void Generic_Poco_Compiles_And_Is_Usable()
        {
            // No injection involved; simply exercising the type proves it compiled cleanly
            // (a stray ACEDI006 would be the only generator output, and it is now suppressed).
            var payload = new SilentPayload { Value = 7 };
            var clone = payload.Clone();

            Assert.AreEqual(7, clone.Value);
            Assert.AreNotSame(payload, clone);
        }

        [Test]
        public void Generic_With_Inject_Members_Still_Injects_Via_Reflection([Values(true, false)] bool useGeneratedPlans)
        {
            // Generic types never get a generated plan, so this always resolves via reflection
            // regardless of the flag. The ACEDI006 info is expected for this type at compile time.
            Injector.UseGeneratedPlans = useGeneratedPlans;

            var builder = new ContainerBuilder();
            builder.Register<Service>(Lifetime.Singleton).As<IService>();
            builder.Register<InjectingGeneric<int>>(Lifetime.Transient);
            using var root = builder.Build();

            var target = root.Resolve<InjectingGeneric<int>>();

            Assert.IsNotNull(target.Service, $"generic reflection fallback, useGeneratedPlans={useGeneratedPlans}");
        }
    }
}
