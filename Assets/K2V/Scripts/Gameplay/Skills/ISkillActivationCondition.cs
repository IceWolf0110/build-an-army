namespace Watermelon.K2V.Scripts.Gameplay.Skills {
	/// <summary>
	/// Optional gate checked by SkillFactory before activating a random skill.
	/// Return true when the skill is allowed to be selected at this moment.
	/// </summary>
	public interface ISkillActivationCondition {
		bool CanActivate(ISkillBearer bearer);
	}
}