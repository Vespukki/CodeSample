/*  This file is a compilation of a few related files that work together to create a slay the spire style relic system in one of my projects.

    For the sake of authenticity, I am presenting this code as-is without modifying or adding any comments.

    My focus when writing code like this is to comparmentalize as much as I can, so that all of the thinky stuff is done in the parent classes, and the base classes define
    as little procedure as possible.
*/

using AutoFactory;
using RogueTurn.Attacks;
using RogueTurn.Buffs;
using RogueTurn.Data;
using RogueTurn.Items;
using RogueTurn.Shops;
using RogueTurn.Units;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RogueTurn.Relics
{
    public class RelicObject : IEventSubscriber, IDisplayable
    {
        public Relic relic;
        public List<Modifier> relicComponents = new();

        public UnitController owner;

        private Sprite _sprite;
        public Sprite Sprite
        {
            get
            {
                return _sprite;
            }
            set
            {
                _sprite = value;
                IDisplayable.InvokeDisplayChange(this);
            }
        }

        //IDisplayable stuff
        public string DisplayName => relic.name;
        public string Description => relic.name;
        public Sprite DisplaySprite => Sprite;


        public RelicObject(Relic relic, UnitController owner = null)
        {
            Debug.Log(relic.name);
            this.relic = relic;

            if (owner == null)
            {
                if (AllyHolder.instance != null)
                {
                    this.owner = AllyHolder.instance.allies[0];
                }
            }
            else
            {
                this.owner = owner;
            }

            relicComponents = relic.GenerateComponents(this);
            Sprite = relic.lootSprite;
        }

        public void Subscribe()
        {
            foreach (Modifier component in relicComponents)
            {
                if (component is IEventSubscriber)
                {
                    (component as IEventSubscriber).Subscribe();
                }
            }
        }

        public void Unsubscribe()
        {
            foreach (Modifier component in relicComponents)
            {
                if (component is IEventSubscriber)
                {
                    (component as IEventSubscriber).Unsubscribe();
                }
            }
        }

        public void OnGain() {
            foreach (Modifier component in relicComponents) {
                component.OnGain();
            }
        }

        public void OnLose() {
            foreach (Modifier component in relicComponents) {
                component.OnLose();
            }
        }
    }

    [System.Serializable]
    public abstract class Relic : LootDataSO, IFactoryGeneratable, IBuyable
    {
        public delegate void RelicGainDelegate(RelicObject relic);
        public static event RelicGainDelegate OnGiveRelicDialogue;

        public delegate void RelicUnlockDelegate(Relic relic);
        public static event RelicUnlockDelegate OnRelicUnlock;

        public int Value;
        public int rarityWeight;

        //public string DisplayName => Name;

        //public Sprite DisplaySprite => RelicSprite;

        //public string Description => Name;

        int IBuyable.RarityWeight => rarityWeight;

        public void InvokeRelicUnlock()
        {
            OnRelicUnlock?.Invoke(this);
        }

        public void AddRelicFromDialogue()
        {
            OnGiveRelicDialogue?.Invoke(new RelicObject(this));
        }

        public abstract List<Modifier> GenerateComponents(RelicObject relicObject);



        public virtual void SubscribeUnlock()
        {
            //AllyController.OnTakeDamage += DamageInfo;
        }

        public virtual void UnsubscribeUnlock()
        {
            //AllyController.OnTakeDamage -= DamageInfo;
        }

        public void BuyAction(BuyableActionType action)
        {
            if (action == BuyableActionType.UNLOCK)
            {
                GameDataManager.instance.unlockedRelicTypes.Add(this.GetType());
            }
            else if (action == BuyableActionType.ACQUIRE)
            {
                RelicBought(new RelicObject(this));
            }
        }

        private void RelicBought(RelicObject relic)
        {
            AllyHolder.instance.AddRelic(relic);
        }

        public override void ExecutePickup()
        {
            AllyHolder.instance.AddRelic(new RelicObject(this));
        }
    }

    public abstract class Modifier
    {
        public bool wasGained = false;
        public int cooldown;
        private int maxCooldown;
        public Modifier(int cooldown, int maxCooldown)
        {
            this.cooldown = cooldown;
            this.maxCooldown = maxCooldown;
        }

        public bool CooldownCheck()
        {
            if (cooldown <= 0)
            {
                SetCooldown(maxCooldown);
                return true;
            }
            else
            {
                SetCooldown(cooldown - 1);
                return false;
            }
        }

        public virtual void OnGain()
        {
            wasGained = true;
        }

        public virtual void OnLose()
        {
            // need this?
            wasGained = false;
        }


        public void SetCooldown(int newCooldown)
        {
            cooldown = newCooldown;
        }
    }

    public class HotHoney : Relic
    {
        public override List<Modifier> GenerateComponents(RelicObject relicObject)
        {
            return new() { new AddFireModifier() };
        }

        public class AddFireModifier : OnHitModifier
        {
            public AddFireModifier() : base(0, 0)
            {

            }

            public override string DamageModify(HitDTO hitDTO)
            {
                base.DamageModify(hitDTO);

                if (IsAllyAttackingEnemy(hitDTO))
                {
                    hitDTO.riders.Add(new FireRider());
                    return "Added 1 fire Rider";
                }
                return "";
            }

            public class FireRider : AttackRider
            {
                public override void Execute(AttackEndDTO attackDTO, HitDTO hitDTO)
                {
                    base.Execute(attackDTO, hitDTO);
                    hitDTO.target.AddBuff(new OnFireBuff(4, hitDTO.target));
                }
            }
        }
    }

    public class GoldRelic : Relic
    {
        public override List<Modifier> GenerateComponents(RelicObject relicObject)
        {
            return new() { new GoldModifier(0, 0) };
        }

        public class GoldModifier : Modifier, IEventSubscriber
        {
            public GoldModifier(int cooldown, int maxCooldown) : base(cooldown, maxCooldown)
            {
            }
            public override void OnGain()
            {
                Debug.Log("GAINNSSSS");
                if (!wasGained)
                {
                    AllyHolder.instance.Gold += 10;
                }
                base.OnGain();
            }

            public void Subscribe()
            {
            }

            public void Unsubscribe()
            {

            }
        }
    }
}
