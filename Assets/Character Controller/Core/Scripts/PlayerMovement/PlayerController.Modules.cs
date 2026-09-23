using System.Collections.Generic;
using UnityEngine;

namespace CharacterMovement
{
    public partial class PlayerController
    {
        private readonly List<SkillModule> _skillModules = new List<SkillModule>();
        private bool _isReady;

        public void RegisterModule(SkillModule module)
        {
            if (module == null || _skillModules.Contains(module))
                return;

            _skillModules.Add(module);
            if (_isReady)
                module.Initialize(this);
        }

        public void UnregisterModule(SkillModule module)
        {
            if (module == null || !_skillModules.Remove(module))
                return;

            if (_isReady)
                module.Cleanup();
        }

        private void InitializeSkillModules()
        {
            foreach (SkillModule module in GetComponents<SkillModule>())
            {
                if (!_skillModules.Contains(module))
                    _skillModules.Add(module);
            }

            _isReady = true;

            foreach (SkillModule module in _skillModules)
                module.Initialize(this);
        }

        private void UpdateSkillModules(float deltaTime)
        {
            for (int i = 0; i < _skillModules.Count; i++)
            {
                SkillModule module = _skillModules[i];
                if (module) module.UpdateModule(deltaTime);
            }
        }

        private void FixedUpdateSkillModules(float deltaTime)
        {
            for (int i = 0; i < _skillModules.Count; i++)
            {
                SkillModule module = _skillModules[i];
                if (module) module.FixedUpdateModule(deltaTime);
            }
        }

        private void CleanupSkillModules()
        {
            for (int i = _skillModules.Count - 1; i >= 0; i--)
            {
                SkillModule module = _skillModules[i];
                if (module) module.Cleanup();
            }

            _skillModules.Clear();
            _isReady = false;
        }
    }
}
