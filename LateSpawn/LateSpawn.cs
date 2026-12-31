using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins;
using MEC;
using PlayerRoles;

namespace LateSpawn
{
	public class LateSpawn : Plugin<Config>
	{
		private readonly Random rnd = new Random();
		private readonly HashSet<string> playedIds = new HashSet<string>();
		private DateTime roundStart;
		private bool roundActive;
		private int roundNumber;
		public override string Name => "LateSpawn";
		public override string Author => "adasjusk";
		public override string Description => "Late joins player to a class";
		public override Version Version => new Version(3, 0, 0);
		public override Version RequiredApiVersion => new Version(LabApi.Features.LabApiProperties.CompiledVersion);
		public override void Enable()
		{
			ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
			ServerEvents.RoundStarted += OnRoundStarted;
			ServerEvents.RoundEnded += OnRoundEnded;
			PlayerEvents.Joined += OnPlayerJoin;
			PlayerEvents.Spawned += OnPlayerSpawned;
		}
		public override void Disable()
		{
			ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
			ServerEvents.RoundStarted -= OnRoundStarted;
			ServerEvents.RoundEnded -= OnRoundEnded;
			PlayerEvents.Joined -= OnPlayerJoin;
			PlayerEvents.Spawned -= OnPlayerSpawned;
			roundActive = false;
			playedIds.Clear();
		}
		private void OnWaitingForPlayers()
		{
			roundActive = false;
			playedIds.Clear();
		}
		private void OnRoundStarted()
		{
			roundNumber++;
			roundStart = DateTime.UtcNow;
			playedIds.Clear();
			foreach (Player player in Player.ReadyList)
				RememberPlayer(player);
			roundActive = true;
		}
		private void OnRoundEnded(RoundEndedEventArgs ev)
		{roundActive = false;}
		private void OnPlayerSpawned(PlayerSpawnedEventArgs ev)
		{
			if (roundActive && ev.Player != null && ev.Player.IsAlive)
				RememberPlayer(ev.Player);
		}
		private void RememberPlayer(Player player)
		{
			if (!string.IsNullOrEmpty(player.UserId))
				playedIds.Add(player.UserId);
		}
		private void OnPlayerJoin(PlayerJoinedEventArgs ev)
		{
			Player player = ev.Player;
			if (!roundActive || player == null || player.IsHost || player.IsNpc || player.IsDummy)
				return;
			int joinedRound = roundNumber;
			Timing.CallDelayed(Math.Max(0.1f, Config.SpawnDelaySeconds), () =>
			{
				try
				{SpawnLatePlayer(player, joinedRound);}
				catch (Exception ex)
				{Logger.Error($"Late spawn failed: {ex}");}
			});
		}
		private void SpawnLatePlayer(Player player, int joinedRound)
		{
			if (!roundActive || joinedRound != roundNumber || player.IsDestroyed)
				return;
			// already got a role
			if (player.Role != RoleTypeId.None && player.Role != RoleTypeId.Spectator)
				return;
			double secondsLate = (DateTime.UtcNow - roundStart).TotalSeconds;
			if (playedIds.Contains(player.UserId))
			{
				MakeSpectator(player, Config.AlreadyPlayedMessage, secondsLate);
				return;
			}
			if (secondsLate > Config.LateJoinLimitSeconds)
			{
				MakeSpectator(player, Config.TooLateMessage, secondsLate);
				return;
			}
			RoleTypeId role = ChooseWeightedRole();
			player.Role = role;
			Announce(player, Config.SpawnedMessage, secondsLate, role);
		}
		private void MakeSpectator(Player player, string message, double secondsLate)
		{
			player.Role = RoleTypeId.Spectator;
			Announce(player, message, secondsLate, RoleTypeId.Spectator);
		}
		private void Announce(Player player, string message, double secondsLate, RoleTypeId role)
		{
			if (string.IsNullOrEmpty(message))
				return;
			string text = message
				.Replace("{seconds}", secondsLate.ToString("F1", CultureInfo.InvariantCulture))
				.Replace("{role}", role.ToString());
			player.SendBroadcast(text, Config.BroadcastSeconds, Broadcast.BroadcastFlags.Normal, false);
		}
		private RoleTypeId ChooseWeightedRole()
		{
			bool skeletonFull = Player.List.Count(p => p.Role == RoleTypeId.Scp3114) >= Config.MaxScp3114;
			List<KeyValuePair<RoleTypeId, double>> roles = (Config.RoleChances ?? new Dictionary<RoleTypeId, double>())
				.Where(r => r.Value > 0.0 && !(skeletonFull && r.Key == RoleTypeId.Scp3114))
				.ToList();
			if (roles.Count == 0)
				return RoleTypeId.ClassD;
			double roll = rnd.NextDouble() * roles.Sum(r => r.Value);
			foreach (var entry in roles)
			{
				roll -= entry.Value;
				if (roll <= 0.0)
					return entry.Key;
			}
			return roles[roles.Count - 1].Key;
}	}	}