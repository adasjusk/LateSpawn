using System.Collections.Generic;
using System.ComponentModel;
using PlayerRoles;
namespace LateSpawn
{
	public class Config
	{
		[Description("Role chances. Bigger number = more often")]
		public Dictionary<RoleTypeId, double> RoleChances { get; set; } = new Dictionary<RoleTypeId, double>
		{
			{ RoleTypeId.ClassD, 40.0 },
			{ RoleTypeId.Scientist, 20.0 },
			{ RoleTypeId.FacilityGuard, 60.0 },
			{ RoleTypeId.Scp3114, 5.0 },
		};
		[Description("SCP-3114 is not picked when this many are already alive")]
		public int MaxScp3114 { get; set; } = 1;
		[Description("Seconds after round start when a late player still gets a role")]
		public float LateJoinLimitSeconds { get; set; } = 60f;
		[Description("Seconds between joining and spawning")]
		public float SpawnDelaySeconds { get; set; } = 1.5f;
		public ushort BroadcastSeconds { get; set; } = 8;
		[Description("Messages. {seconds} and {role} are replaced. Empty = no message")]
		public string SpawnedMessage { get; set; } = "You joined {seconds}s late.\nYou have been spawned as a {role}.";
		public string TooLateMessage { get; set; } = "You joined too late ({seconds}s).\nYou are now a Spectator.";
		public string AlreadyPlayedMessage { get; set; } = "You already played this round.\nYou are now a Spectator.";
	}
}