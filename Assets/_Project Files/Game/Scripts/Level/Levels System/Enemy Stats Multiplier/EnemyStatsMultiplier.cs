namespace Watermelon {
	[System.Serializable]
	public class EnemyStatsMultiplier {
		public float damage = 1f;
		public float fireRate = 1f;
		
		public static EnemyStatsMultiplier operator +(EnemyStatsMultiplier a, EnemyStatsMultiplier b) {
			return new EnemyStatsMultiplier {
				damage = a.damage + b.damage,
				fireRate = a.fireRate + b.fireRate
			};
		}
	}
}