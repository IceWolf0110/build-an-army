using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Utilities;
using Watermelon;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gameplay.Appearances {
    public class ObjectAppearance : MonoBehaviour {
        [BoxGroup("Setup"), SerializeField] private Transform _appearanceContainer;
        [BoxGroup("Setup"), SerializeField] private Appearance _originalAppearance;
        [BoxGroup("Setup"), SerializeField] private bool _allowMultipleAppearance;

        [BoxGroup("Runtime"), ReadOnly, Sirenix.OdinInspector.ShowInInspector] private List<Appearance> _currentAppearances;

        public Transform AppearanceContainer => _appearanceContainer;
        public Appearance CurrentAppearance => _currentAppearances != null && _currentAppearances.Count > 0 ? _currentAppearances[0] : _originalAppearance;
        public Renderer Renderer => CurrentAppearance.Renderer;

        private void Awake() {
            if (_originalAppearance) {
                _originalAppearance.SetShowAppearance(true);
                _originalAppearance.onSendMessage.AddListener(InvokeMessage);
            }

            foreach (Transform child in _appearanceContainer) {
                if (child != _originalAppearance.transform) {
                    Destroy(child.gameObject);
                }
            }
        }

        public void HideOriginalAppearance() {
            if (_originalAppearance) {
                _originalAppearance.SetShowAppearance(false);
            }
        }

        /// <summary>
        /// Original Appearance is the serialized attribute, by changing it while in the Editor, it will save to the object.
        /// </summary>
        /// <param name="appearancePrefab"></param>
        public Appearance ChangeOriginalAppearance(Appearance appearancePrefab) {
            if (_originalAppearance) {
                if (Application.isPlaying) {
                    Destroy(_originalAppearance.gameObject);
                }
                else {
                    DestroyImmediate(_originalAppearance.gameObject);
                }
            }

            #if UNITY_EDITOR
            if (!Application.isPlaying) {
                _originalAppearance = (Appearance)PrefabUtility.InstantiatePrefab(appearancePrefab, _appearanceContainer);
                return _originalAppearance;
            }
            #endif
            
            _originalAppearance = Instantiate(appearancePrefab, _appearanceContainer);
            return _originalAppearance;
        }

        /// <summary>
        /// Set the new appearance for the GridAppearance at the given index
        /// </summary>
        /// <param name="appearancePrefab">The appearance prefab to instantiate and set</param>
        /// <param name="index">The index of the current appearances, index will always be 0 if Allow Multiple Appearance is turned off</param>
        /// <returns>The new appearance that has set</returns>
        public Appearance SetAppearance(Appearance appearancePrefab, int index = 0) {
            if (appearancePrefab == null) {
                return null;
            }

            _currentAppearances ??= new(1);

            if (_currentAppearances.Count == 0) {
                if (_originalAppearance) {
                    _originalAppearance.SetShowAppearance(false);
                    _originalAppearance.onSendMessage.RemoveListener(InvokeMessage);
                }
            }
            else if (!_allowMultipleAppearance) {
                _currentAppearances[0].SetShowAppearance(false);
                _currentAppearances[0].onSendMessage.RemoveListener(InvokeMessage);
            }

            // Validate index
            if (index < 0 || !_allowMultipleAppearance) index = 0;
            if (index >= _currentAppearances.Count) {
                index = _currentAppearances.Count;
                _currentAppearances.Add(null);
            }

            Appearance newAppearance = Instantiate(appearancePrefab, _appearanceContainer);
            SetGameObjectLayer(newAppearance.gameObject, gameObject.layer);
            _currentAppearances[index] = newAppearance;
            _currentAppearances[index].SetShowAppearance(true);
            _currentAppearances[index].onSendMessage.AddListener(InvokeMessage);

            return newAppearance;
        }

        public void SetShowAppearances(bool enable) {
            if (_currentAppearances != null && _currentAppearances.Count > 0) {
                foreach (var appearance in _currentAppearances) {
                    appearance.SetShowAppearance(enable);
                }
            } else if (_originalAppearance != null) {
                _originalAppearance.SetShowAppearance(enable);
            }
        }

        public void SetShowAppearance(bool enable, int index) {
            if (_currentAppearances != null && _currentAppearances.Count > 0) {
                if (index < 0 || index >= _currentAppearances.Count) {
                    return;
                }
                _currentAppearances[index].SetShowAppearance(enable);
            } else if (_originalAppearance != null) {
                _originalAppearance.SetShowAppearance(enable);
            }
        }

        public bool HasAppearance(Appearance appearance) {
            if (_originalAppearance == appearance) {
                return true;
            }

            foreach (var app in _currentAppearances) {
                if (app == appearance) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Send message gotten from the Appearance (mostly from Animation) to all Component in the gameObject.
        /// For example: The message "Respawn" that will work for CharacterControl
        /// </summary>
        /// <param name="message">The message to send</param>
        public void InvokeMessage(string message) {
            gameObject.SendMessage(message);
        }

        public void SetEmissionColor(Color color) {
            if (_currentAppearances != null && _currentAppearances.Count > 0) {
                foreach (var appearance in _currentAppearances) {
                    appearance.SetEmissionColor(color);
                }
            } else {
                CurrentAppearance.SetEmissionColor(color);
            }
        }

        public void SetBaseColor(Color color) {
            if (_currentAppearances != null && _currentAppearances.Count > 0) {
                foreach (var appearance in _currentAppearances) {
                    appearance.SetBaseColor(color);
                }
            } else {
                CurrentAppearance.SetBaseColor(color);
            }
        }
        
        private void SetGameObjectLayer(GameObject obj, int newLayer) {
            obj.layer = newLayer;

            foreach (Transform child in obj.transform) {
                SetGameObjectLayer(child.gameObject, newLayer);
            }
        }
    }
}
