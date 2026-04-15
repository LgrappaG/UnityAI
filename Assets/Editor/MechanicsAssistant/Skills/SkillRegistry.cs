using System;
using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Registry for discovering and managing skills.
    /// Enables extensibility: custom skills can be registered at runtime.
    /// </summary>
    public class SkillRegistry
    {
        private readonly Dictionary<string, ISkill> _skills = new();

        /// <summary>Register a skill in the registry.</summary>
        public void Register(ISkill skill)
        {
            if (skill == null)
                throw new ArgumentNullException(nameof(skill));

            _skills[skill.SkillName] = skill;
        }

        /// <summary>Get a skill by name.</summary>
        public ISkill Get(string skillName)
        {
            if (_skills.TryGetValue(skillName, out var skill))
                return skill;

            return null;
        }

        /// <summary>Get all registered skills.</summary>
        public List<ISkill> GetAll() => new(_skills.Values);

        /// <summary>Check if a skill is registered.</summary>
        public bool Contains(string skillName) => _skills.ContainsKey(skillName);

        /// <summary>Unregister a skill.</summary>
        public void Unregister(string skillName) => _skills.Remove(skillName);

        /// <summary>Clear all registered skills.</summary>
        public void Clear() => _skills.Clear();
    }
}
