using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace PaperFly.RenderKit.Validation.Lods
{
    /// <summary>
    /// Уровни детализации одного объекта модели: Bench.v1_LOD0, Bench.v1_LOD1 и дальше.
    /// </summary>
    internal sealed class LodSet
    {
        private LodSet(
            GameObject owner,
            IReadOnlyList<MeshRenderer[]> levels)
        {
            this.Owner = owner;
            this.Levels = levels;
        }

        /// <summary>
        /// Объект, на который ставится LOD Group.
        /// </summary>
        public GameObject Owner { get; }

        /// <summary>
        /// Рендереры уровней, начиная с LOD0.
        /// </summary>
        public IReadOnlyList<MeshRenderer[]> Levels { get; }

        // Уровни подряд с LOD0. О пропущенных уровнях предупреждает правило проверки «LOD».
        private static List<MeshRenderer[]> GetLevels(IEnumerable<(int Level, MeshRenderer Renderer)> members)
        {
            var byLevel = members.ToLookup(
                member => member.Level,
                member => member.Renderer);

            var levels = new List<MeshRenderer[]>();

            while (byLevel.Contains(levels.Count))
            {
                levels.Add(byLevel[levels.Count].ToArray());
            }

            return levels;
        }

        // По соглашению уровни лежат в своём пустом родителе, и группа ставится на него. Если родитель общий, она ставится
        // на LOD0: новый объект изменил бы пути, по которым префабы помнят правки модели.
        private static GameObject GetOwner(
            Transform parent,
            bool isOwnParent,
            GameObject detailed)
            => isOwnParent && !parent.TryGetComponent<Renderer>(out _)
                ? parent.gameObject
                : detailed;

        private static bool TryGetMember(
            Transform child,
            out string name,
            out (int Level, MeshRenderer Renderer) member)
        {
            member = default;

            if (!NameGrammar.TrySplitLod(
                    child.name,
                    out name,
                    out var level)
             || !child.TryGetComponent<MeshRenderer>(out var renderer)
             || !child.TryGetComponent<MeshFilter>(out var filter)
             || filter.sharedMesh == null)
            {
                return false;
            }

            member = (level, renderer);

            return true;
        }

        /// <summary>
        /// Находит в модели наборы хотя бы из двух уровней.
        /// </summary>
        /// <param name="root">Корень модели.</param>
        /// <returns>Наборы.</returns>
        public static List<LodSet> FindAll(GameObject root)
        {
            var sets = new List<LodSet>();

            foreach (var parent in ModelHierarchy.GetAll(root))
            {
                var members = new Dictionary<string, List<(int Level, MeshRenderer Renderer)>>();

                foreach (Transform child in parent)
                {
                    if (!TryGetMember(
                            child,
                            out var name,
                            out var member))
                    {
                        continue;
                    }

                    if (!members.TryGetValue(
                            name,
                            out var list))
                    {
                        list = new List<(int Level, MeshRenderer Renderer)>();
                        members[name] = list;
                    }

                    list.Add(member);
                }

                foreach (var (name, list) in members)
                {
                    var levels = GetLevels(list);

                    if (levels.Count < 2)
                    {
                        continue;
                    }

                    // Кроме уровней в своём родителе бывают части без LOD, тогда его выдаёт имя.
                    var isOwnParent =
                        members.Count == 1
                     && (parent.childCount == list.Count
                      || string.Equals(
                             parent.name,
                             name,
                             StringComparison.Ordinal));

                    var owner =
                        GetOwner(
                            parent,
                            isOwnParent,
                            levels[0][0].gameObject);

                    sets.Add(
                        new LodSet(
                            owner,
                            levels));
                }
            }

            return sets;
        }
    }
}
