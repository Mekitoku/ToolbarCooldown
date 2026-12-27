using System;
using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Interfaces;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.Weapons.Guns;
using Sandbox.Game.World;
using IMyTerminalBlock = Sandbox.ModAPI.Ingame.IMyTerminalBlock;

namespace ToolbarCooldown
{
    /// <summary>Reads the reload progress of a toolbar item.</summary>
    public class CooldownReader
    {
        /// <summary>Progress of an item that is not reloading.</summary>
        public const float Ready = 1f;

        // Searching the blocks of a group is expensive, so the result is kept for a while.
        private const int GroupRefreshInterval = 60;

        private class Group
        {
            public MyToolbarItem Item;
            public int Countdown;
            public readonly List<IMyTerminalBlock> Blocks = new List<IMyTerminalBlock>();
        }

        private readonly Group[] _groups;

        public CooldownReader(int slots)
        {
            _groups = new Group[slots];
        }

        /// <summary>Returns the progress from 0 (just fired) to 1 (ready).</summary>
        public float GetProgress(int slot, MyToolbarItem item)
        {
            // Blocks of an old group would keep their whole grid in memory.
            if (!(item is MyToolbarItemTerminalGroup))
                _groups[slot] = null;

            switch (item)
            {
                case MyToolbarItemWeapon weapon:
                    return GetWeaponProgress(weapon);
                case MyToolbarItemTerminalBlock block:
                    return GetBlockProgress(block.Block);
                case MyToolbarItemTerminalGroup group:
                    return GetGroupProgress(slot, group);
                default:
                    return Ready;
            }
        }

        /// <summary>
        /// All guns of one type on the ship. The game fires the ones that are ready,
        /// so like in the game the gun that is ready next counts.
        /// </summary>
        private static float GetWeaponProgress(MyToolbarItemWeapon item)
        {
            var weapons = (MySession.Static?.ControlledEntity as MyShipController)?.GridSelectionSystem?.WeaponSystem;
            if (weapons == null || item.Definition == null || !weapons.HasGunsOfId(item.Definition.Id))
                return Ready;

            float best = -1f;
            foreach (var gun in weapons.GetGunsById(item.Definition.Id))
            {
                float progress = GetGunProgress(gun as IMyReloadableWeapon);
                if (progress < Ready)
                    best = Math.Max(best, progress);
            }
            return best < 0f ? Ready : best;
        }

        /// <summary>
        /// An action on a group goes to all of its blocks, so the slowest block counts:
        /// the circle is full when the whole group is ready.
        /// </summary>
        private float GetGroupProgress(int slot, MyToolbarItemTerminalGroup item)
        {
            Group group = _groups[slot] ?? (_groups[slot] = new Group());
            if (!ReferenceEquals(group.Item, item) || --group.Countdown <= 0)
            {
                group.Item = item;
                group.Countdown = GroupRefreshInterval;
                group.Blocks.Clear();
                item.FetchAllBlocks(group.Blocks);
            }

            float slowest = Ready;
            foreach (IMyTerminalBlock block in group.Blocks)
            {
                // Damaged or switched off blocks may never get ready and would block the circle.
                if (block is MyFunctionalBlock functional && functional.IsFunctional && functional.Enabled)
                    slowest = Math.Min(slowest, GetBlockProgress(functional));
            }
            return slowest;
        }

        private static float GetBlockProgress(MyTerminalBlock block)
        {
            if (block == null || block.MarkedForClose)
                return Ready;

            if (block is IMyReloadableWeapon gun)
                return GetGunProgress(gun);

            if (block is MyJumpDrive jumpDrive)
                return Limit(jumpDrive.StoredPowerRatio);

            return block.Components.TryGet(out MyEntityCapacitorComponent capacitor)
                ? Limit(capacitor.ChargeFactorExtrapolated)
                : Ready;
        }

        private static float GetGunProgress(IMyReloadableWeapon gun)
        {
            // The game turns the indicator off for the short pause between two shots of a salvo.
            return gun != null && gun.ShowReloadIndicator() ? Limit(gun.GetGunReloadFactor()) : Ready;
        }

        private static float Limit(float progress)
        {
            return float.IsNaN(progress) ? Ready : Math.Max(0f, Math.Min(Ready, progress));
        }
    }
}
