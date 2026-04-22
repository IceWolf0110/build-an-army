using System;
using UnityEngine;
using UnityEngine.Events;

namespace Watermelon {
	public class ObjectDetector : MonoBehaviour {
		[SerializeField] private LayerMask playerLayerMask;

		public UnityEvent<Transform> onObjectEnter;
		public UnityEvent<Transform> onObjectExit;

		private void OnTriggerEnter(Collider other) {
			if (((1 << other.gameObject.layer) & playerLayerMask.value) != 0) {
				onObjectEnter?.Invoke(other.transform);
			}
		}
		
		private void OnTriggerExit(Collider other) {
			if (((1 << other.gameObject.layer) & playerLayerMask.value) != 0) {
				onObjectExit?.Invoke(other.transform);
			}
		}
	}
}