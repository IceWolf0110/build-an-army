using UnityEngine;
using UnityEngine.Events;

namespace Watermelon {
	public class UIWaitForOpponents : MonoBehaviour {
		[SerializeField] private Animator _anim;

		public UnityEvent onCompletelyFadeOut;
		public UnityEvent onFinished;

		public void PlayAnim() {
			_anim.SetBool("enable", true);
		}

		public void StopAnim() {
			_anim.SetBool("enable", false);
		}

		/// <summary>
		/// Call from Animator
		/// </summary>
		public void InvokeCompletelyFadeOut() {
			onCompletelyFadeOut?.Invoke();
		}
		
		/// <summary>
		/// Call from Animator
		/// </summary>
		public void InvokeOnFinished() {
			onFinished?.Invoke();
		}
	}
}