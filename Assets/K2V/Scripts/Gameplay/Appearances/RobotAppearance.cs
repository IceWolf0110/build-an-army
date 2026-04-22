using UnityEngine;
using Utilities;
using Watermelon;

namespace Gameplay.Appearances {
	public class RobotAppearance : Appearance {
				[BoxGroup("Robot Setup"), SerializeField] private Transform _shootPosition;
				[BoxGroup("Robot Setup"), SerializeField] private ParticleSystem _shootVfx;
				[BoxGroup("Robot Setup"), SerializeField] private AnimatorParameter _walkParam = new("isWalking");
				[BoxGroup("Robot Setup"), SerializeField] private AnimatorParameter _shootParam = new("shoot");

		public Transform ShootPosition => _shootPosition;
		
		public void SetIsWalking(bool isActive) {
			_walkParam.SetBool(Animator, isActive);
		}
		
		public void SetShoot() {
			_shootParam.SetTrigger(Animator);
		}

		public void PlayShootVfx() {
			if (_shootVfx) _shootVfx.Play();
			if (Sounds.shotShotgun != null)
			{
				AudioController.PlaySound(Sounds.shotShotgun);
			}
		}
	}
}