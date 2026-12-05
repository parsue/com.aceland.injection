using System;
using System.Collections.Generic;
using System.Reflection;

namespace AceLand.Injection
{
    /// <summary>Read-only description of a type's injection points (generated plan if any, else reflection).</summary>
    public static class InjectionMetadata
    {
        public static IReadOnlyList<InjectDependency> GetDependencies(Type type)
        {
            var list = new List<InjectDependency>();
            CollectChain(type, type, list);   // base-first, mirrors runtime injection order
            return list;
        }

        // Aggregates dependencies along the base chain, one level at a time. Each level is served
        // by its own generated plan when available, otherwise by declared-only reflection. This
        // mirrors the runtime base-chain injection so metadata matches actual behaviour, and the
        // declared-only enumeration guarantees no member is reported twice.
        private static void CollectChain(Type level, Type leaf, List<InjectDependency> list)
        {
            if (level == null || IsBoundary(level)) return;
            CollectChain(level.BaseType, leaf, list);
            CollectLevel(level, ReferenceEquals(level, leaf), list);
        }

        private static void CollectLevel(Type level, bool isLeaf, List<InjectDependency> list)
        {
            if (InjectorPlanRegistry.TryGet(level, out var plan))
            {
                foreach (var d in plan.Dependencies)
                {
                    // Only the concrete leaf type is actually constructed; ignore base ctor deps.
                    if (d.Kind == DependencyKind.Constructor && !isLeaf) continue;
                    list.Add(d);
                }
                return;
            }

            var info = InjectTypeInfo.GetDeclared(level);

            if (isLeaf)
            {
                // Constructors are not captured in declared-only info; use full info for the leaf ctor.
                var full = InjectTypeInfo.Get(level);
                var ctor = full.AttributedConstructor
                           ?? (full.Constructors.Length > 0 ? full.Constructors[0] : null);
                if (ctor != null)
                    foreach (var p in ctor.GetParameters())
                    {
                        var attr = p.GetCustomAttribute<InjectAttribute>();
                        list.Add(new InjectDependency(p.ParameterType, DependencyKind.Constructor, p.Name,
                            p.HasDefaultValue || (attr?.Optional ?? false), attr?.Id));
                    }
            }

            foreach (var m in info.Members)
            {
                if (m.Component != null)
                    list.Add(new InjectDependency(m.MemberType, DependencyKind.Component, m.Member.Name,
                        m.Component.Optional, null, m.Component.Source,
                        m.Component.IncludeInactive, m.Component.IncludeSelf));
                else
                    list.Add(new InjectDependency(m.MemberType,
                        m.Member is FieldInfo ? DependencyKind.Field : DependencyKind.Property,
                        m.Member.Name, m.Inject.Optional, m.Inject.Id));
            }

            foreach (var mt in info.Methods)
                foreach (var p in mt.Parameters)
                    list.Add(new InjectDependency(p.ParameterType, DependencyKind.MethodParameter,
                        $"{mt.Method.Name}({p.Name})", mt.Inject.Optional || p.HasDefaultValue, mt.Inject.Id));
        }

        private static bool IsBoundary(Type t)
            => t == typeof(object) ||
               t == typeof(UnityEngine.MonoBehaviour) ||
               t == typeof(UnityEngine.Component) ||
               t == typeof(UnityEngine.Behaviour) ||
               t == typeof(UnityEngine.ScriptableObject) ||
               t == typeof(UnityEngine.Object);

        public static bool HasAnyInjection(Type type) => GetDependencies(type).Count > 0;
    }
}