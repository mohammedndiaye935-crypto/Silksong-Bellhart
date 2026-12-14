using System.Collections;
using System.Linq;
using GlobalEnums;
using UnityEngine;

namespace BellheartArena
{
    internal sealed partial class Arena
    {
        IEnumerator CheckSeat(PlayerData p)
        {
            while (!Hero || GM.GameState != GameState.PLAYING || GM.IsInSceneTransition || GM.GetSceneNameString() != Home)
                yield return null;
            deadline = Time.realtimeSinceStartup + 70;
            var seat = GameObject.Find("RestBench").LocateMyFSM("Bench Control");
            while (!p.atBench) yield return null;
            p.nailUpgrades = 4;
            Report($"seated request state={State(seat)} busy={Busy}");
            TownInput(true);
            yield return new WaitForSecondsRealtime(.4f);
            for(int n=0; n<30 && !menu; n++) yield return new WaitForSecondsRealtime(.15f);
            Report($"seated open={menu} sitting={p.atBench} t={Time.timeScale} state={State(seat)} pause={GM.inputHandler.PauseAllowed}");
            if (!menu) { Application.Quit(); yield break; }
            TownInput(true);
            yield return new WaitForSecondsRealtime(.5f);
            Report($"seated cancel={!menu} sitting={p.atBench} state={State(seat)} prompt={prompt} pause={GM.inputHandler.PauseAllowed}");
            if (args.Contains("-capture"))
            {
                ScreenCapture.CaptureScreenshot(Application.consoleLogPath + "-seat.png");
                yield return new WaitForSecondsRealtime(.36f);
            }
            TownInput(true);
            yield return new WaitForSecondsRealtime(.25f);
            index = 1;
            var off = SampleDamage(p);
            bindings = AllLocks;
            Report($"damage off={string.Join(",", off)} lock={string.Join(",", SampleDamage(p))}");
            if (args.Contains("-capture"))
            {
                ScreenCapture.CaptureScreenshot(Application.consoleLogPath + "-menu.png");
                yield return new WaitForSecondsRealtime(.4f);
            }
            Challenge();
            yield return new WaitForSecondsRealtime(.35f);
            Report($"seated start state={State(seat)} sitting={p.atBench} phase={phase}");
            while (phase != Phase.Fighting) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            Report($"seated fight level={p.nailUpgrades} nail={p.nailDamage} hp={p.health} silk={p.silk} input={Hero.CanInput()}");
            p.health = 1;
            Hero.TakeDamage(Hero.gameObject, CollisionSide.left, 2, HazardType.ENEMY, DamagePropertyFlags.None, false);
            yield return new WaitForSecondsRealtime(.5f);
            Report($"hurt hp={p.health} result={result} hits={hits}");
            while (!hiddenHero && phase == Phase.Fighting && result != null) yield return null;
            Report($"fallen hero hidden={hiddenHero && hiddenHero.forceRenderingOff} effect={endingActor?.name} wait={defeatEndsAt}");
            while (phase != Phase.Outside) yield return null;
            yield return new WaitForSecondsRealtime(.7f);
            Report($"seated home result={result} menu={menu} standing={!p.atBench} restored={p.nailUpgrades == 4 && p.nailDamage == 21 && p.health == 9 && p.geo == 1773 && !Hero.cState.dead} visible={Hero.IsRendererEnabled && !Hero.GetComponent<MeshRenderer>().forceRenderingOff}");
            CloseMenu();
            yield return new WaitForSecondsRealtime(.55f);
            Report($"seated done input={Hero.CanInput()} prompt={prompt}");
            Application.Quit();
        }
    }
}
