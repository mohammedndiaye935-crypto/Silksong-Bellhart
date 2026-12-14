using GlobalEnums;
using UnityEngine;
#if ARENA_PROBE
using System.Linq;
#endif

namespace BellheartArena
{
    internal sealed partial class Arena
    {
        // 首领被击败时往往已经移除本体，后续的蒸汽、爆开、着地和离场由另一个对象播放。
        GameObject endingActor;
        tk2dSpriteAnimator endingAnimation;
        PlayMakerFSM endingControl;
        MeshRenderer hiddenHero;
        float elapsed, sinceResult, defeatEndsAt, lastMotion, veil, revealAt;
        const float DefeatFade = .65f;
        bool fading, watchingCorpse;

        static void DeathActor(EnemyDeathEffects __instance, GameObject __result)
        {
            if (!Fighting || !__result || !__instance || (self.result != null && self.result != "Victoire")) return;
            string name = __instance.name;
            var d = self.duel;
            if (name == d.Target || (d.Room is "Weave_03" or "Clover_10" or "Cog_Dancers" && name.StartsWith(d.Target)))
                self.WatchActor(__result, true);
        }

        void WatchActor(GameObject actor, bool corpse = false)
        {
            watchingCorpse = corpse;
            endingActor = actor;
            if (!actor) return;
            endingControl = actor.LocateMyFSM("Control") ?? actor.GetComponent<PlayMakerFSM>();
            endingAnimation = actor.GetComponent<tk2dSpriteAnimator>();
        }

        void ClearEnding()
        {
            if (hiddenHero) hiddenHero.forceRenderingOff = false;
            hiddenHero = null;
            endingAnimation = null;
            endingActor = null;
            endingControl = null;
            elapsed = sinceResult = defeatEndsAt = lastMotion = veil = revealAt = 0;
            fading = watchingCorpse = false;
        }

        void End(string message)
        {
            if (!Fighting || result != null) return;
            result = message;
            if (message == "Victoire")
            {
                RecordVictory();
                if (!endingActor) WatchActor(GameObject.Find(duel.Target));
            }
            GM.playerData.disableInventory = true;
            Hero.SetDamageMode(DamageMode.NO_DAMAGE);
#if ARENA_PROBE
            if (testing && args.Contains("-trace-ending")) StartCoroutine(TraceEnding());
#endif
        }

        bool MotionPending(string state)
        {
            if (endingAnimation && endingAnimation.Playing && endingAnimation.CurrentClip is { } clip &&
                (clip.wrapMode == tk2dSpriteAnimationClip.WrapMode.Once ||
                 clip.wrapMode == tk2dSpriteAnimationClip.WrapMode.LoopSection && endingAnimation.CurrentFrame < clip.loopStart))
                return true;
            // 循环播放的动作也可能属于离场演出的一环，例如落地后等待起跳。
            // 只看本次生成的退场对象，避免把首领本体战斗或待机中的循环当作演出。
            if (!watchingCorpse || !endingControl || !endingControl.isActiveAndEnabled ||
                state is "End Pause" or "Jump Away" or "Idle" or "End") return false;
            var current = endingControl.Fsm.ActiveState;
            if (current != null)
                foreach (var transition in current.Transitions)
                    if (transition.EventName is "FINISHED" or "LAND" or "ANIM END" or "LANDED") return true;
            return false;
        }

        bool VictoryFinished()
        {
            // 演出用游戏时间，命中顿帧和慢动作不应消耗动画时长。剧情分支可能永久等待交互。
            if (sinceResult > 18 || elapsed >= 12 || (elapsed > .4f && TogglePressed)) return true;
            var state = endingControl ? endingControl.ActiveStateName : "";
            var scene = finale ? finale.ActiveStateName : "";
            bool present = endingActor && endingActor.activeInHierarchy;
            if (present && MotionPending(state)) lastMotion = elapsed;
            if (elapsed < lastMotion + .65f) return false;
            switch (duel.Room)
            {
                // 这两场在爆开后还有一次完整的潜入或跃离动作。
                case "Bone_05":
                    return watchingCorpse ? !present || state is "End Pause" or "End" : elapsed >= 8;
                case "Bone_East_12":
                    return watchingCorpse ? !present || state is "Jump Away" or "End" : elapsed >= 8;
                case "Cog_Dancers":
                    return (scene == "End" && elapsed > 1.35f) || elapsed > 5;
                case "Cradle_03":
                    // 落地之后是需要玩家操作的主线结局。
                    return (scene == "Disappear" && elapsed > 4.3f) || elapsed > 7;
            }
            if ((present && state is "Steam" or "Stagger" or "Submerge" or "Air" or "Air 2" or "Death Steam") ||
                scene is "Death Steam" or "Defeat Fall" or "Death Air" or "Final Kill Pause" or "Death Head Antic")
                return false;
            if (scene is "Can Bind" or "Recover End 2" or "Defeat End" or "Death NPC" or "End")
                return elapsed >= 1.6f;
            if (watchingCorpse && (!present || state is "Blow" or "End" or "Idle"))
                return elapsed >= 1.6f && elapsed >= lastMotion + 1.45f;
            // 部分场景用纯粒子或独立的剧情控制器，无法从敌人动画器读取结束事件。
            return elapsed >= 5.4f;
        }

        // 只播放游戏自带的落败演出。真正的 Die 协程还会创建茧、清空念珠并通知主线死亡。
        void PlayDefeat()
        {
            Hero.CancelDamageRecoil();
            Hero.SetDamageMode(DamageMode.NO_DAMAGE);
            GM.playerData.disablePause = true;
            GameCameras.instance.HUDOut();
            Hero.RelinquishControl();
            Hero.AffectedByGravity(false);
            var prefab = Hero.heroDeathMemoryPrefab ? Hero.heroDeathMemoryPrefab : Hero.heroDeathNonLethalPrefab;
            var fx = Instantiate(prefab, Hero.transform.position, Quaternion.identity);
            fx.transform.localScale = Vector3.Scale(Hero.transform.localScale, prefab.transform.localScale);
            var animation = fx.GetComponent<tk2dSpriteAnimator>();
            if (animation) animation.Library = Hero.GetComponent<tk2dSpriteAnimator>().Library;
            hiddenHero = Hero.GetComponent<MeshRenderer>();
            hiddenHero.forceRenderingOff = true;
            fx.SetActive(true);
            WatchActor(fx);
            var sequence = fx.GetComponent<HeroDeathSequence>();
            defeatEndsAt = elapsed + (sequence ? sequence.DeathWait : 3f);
        }

        void AdvanceEnding()
        {
            sinceResult += Time.unscaledDeltaTime;
            elapsed += Time.deltaTime;
            if (!fading)
            {
                if (Hero.DoingHazardRespawn || Hero.cState.hazardDeath || Hero.cState.hazardRespawning)
                {
                    if (sinceResult < 5) return;
                    Hero.HazardRespawnReset();
                    Hero.cState.hazardRespawning = false;
                }
                if (result == "Victoire" && !VictoryFinished()) return;
                if (result == "Défaite")
                {
                    if (elapsed < .12f && sinceResult < 1f) return;
                    if (defeatEndsAt == 0) PlayDefeat();
                    // 让黑幕和原生记忆消散的收尾重合，避免连续两次黑场。
                    if (elapsed < defeatEndsAt - DefeatFade && sinceResult < 9f) return;
                }
                fading = true;
                GM.playerData.disablePause = true;
                Hero.RelinquishControl();
            }
            float duration = result == "Défaite" ? DefeatFade : result == "Victoire" ? .55f : .25f;
            veil = Mathf.MoveTowards(veil, 1, Time.unscaledDeltaTime / duration);
            if (veil < 1 || (elapsed < defeatEndsAt && sinceResult < 9f)) return;
            if (hiddenHero) hiddenHero.forceRenderingOff = false;
            hiddenHero = null;
            Hero.CancelDamageRecoil();
            Hero.StopRoarLock();
            Hero.ResetState();
            Hero.EnterWithoutInput(false);
            Travel(Phase.Returning, Home);
        }
    }
}
