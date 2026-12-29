using System;
using System.Collections.Generic;
using System.Linq;

namespace Monke231
{
    public enum Side { Legal, Illegal }

    /// <summary>One entry in the menu. Every hook is optional.</summary>
    public sealed class Mod
    {
        public readonly string Name;
        public readonly string Info;
        public readonly Category Category;

        public bool Enabled { get; private set; }
        /// <summary>Buttons run once per press instead of staying on.</summary>
        public bool IsButton { get; private set; }
        /// <summary>Only one mod per group can be on, e.g. two speed boosts.</summary>
        public string GroupName { get; private set; }

        private Action _on, _off, _tick, _preMove, _fixed;

        internal Mod(Category category, string name, string info)
        {
            Category = category;
            Name = name;
            Info = info;
        }

        public Mod On(Action a) { _on += a; return this; }
        public Mod Off(Action a) { _off += a; return this; }
        /// <summary>Every rendered frame.</summary>
        public Mod Tick(Action a) { _tick += a; return this; }
        /// <summary>Right before the game works out hand movement.</summary>
        public Mod PreMove(Action a) { _preMove += a; return this; }
        /// <summary>Every physics step.</summary>
        public Mod Fixed(Action a) { _fixed += a; return this; }
        public Mod Group(string name) { GroupName = name; return this; }
        public Mod Button(Action a) { IsButton = true; _on = a; return this; }

        public void Press()
        {
            if (IsButton)
            {
                if (Gate.Allows(this)) Safe(_on);
                return;
            }
            if (Enabled) Disable(); else Enable();
        }

        public void Enable()
        {
            if (Enabled || IsButton || !Gate.Allows(this)) return;
            if (GroupName != null)
                foreach (var other in Registry.All)
                    if (other != this && other.Enabled && other.GroupName == GroupName) other.Disable();
            Enabled = true;
            Safe(_on);
        }

        public void Disable()
        {
            if (!Enabled) return;
            Enabled = false;
            Safe(_off);
        }

        internal void RunTick() => Safe(_tick);
        internal void RunPreMove() => Safe(_preMove);
        internal void RunFixed() => Safe(_fixed);

        // A game update can break a single mod. Switch that one off rather than the whole menu.
        private void Safe(Action a)
        {
            if (a == null) return;
            try { a(); }
            catch (Exception e)
            {
                Plugin.Log?.LogError($"{Name} was turned off after an error: {e}");
                if (!Enabled) return;
                Enabled = false;
                try { _off?.Invoke(); } catch (Exception inner) { Plugin.Log?.LogError(inner); }
            }
        }
    }

    public sealed class Category
    {
        public readonly string Name;
        public readonly Side Side;
        public readonly List<Mod> Mods = new List<Mod>();

        internal Category(string name, Side side) { Name = name; Side = side; }

        public Mod Add(string name, string info)
        {
            var mod = new Mod(this, name, info);
            Mods.Add(mod);
            Registry.All.Add(mod);
            return mod;
        }
    }

    public static class Registry
    {
        public static readonly List<Category> Categories = new List<Category>();
        public static readonly List<Mod> All = new List<Mod>();

        public static Category Legal(string name) => AddCategory(name, Side.Legal);
        public static Category Illegal(string name) => AddCategory(name, Side.Illegal);
        public static int Count(Side side) => All.Count(m => m.Category.Side == side);

        private static Category AddCategory(string name, Side side)
        {
            var category = new Category(name, side);
            Categories.Add(category);
            return category;
        }

        public static void Build()
        {
            if (All.Count > 0) return;
            LegalMods.LegalList.Register();
            IllegalMods.IllegalList.Register();
        }

        public static void DisableAll(Side? side = null)
        {
            foreach (var mod in All)
                if (side == null || mod.Category.Side == side) mod.Disable();
        }
    }
}
