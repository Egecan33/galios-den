package io.github.egecan33.galiosden.console;

import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.EnemyKind;
import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.domain.Loot;
import io.github.egecan33.galiosden.domain.Refusal;
import io.github.egecan33.galiosden.game.GameEvent;
import io.github.egecan33.galiosden.game.GameView;
import io.github.egecan33.galiosden.game.RunResult;
import io.github.egecan33.galiosden.random.Range;
import java.io.PrintStream;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Objects;

/** Turns game events into the console transcript, with the flavour text of the original game. */
public final class ConsoleView implements GameView {

    private static final String RULE = "---------------------------------------------------";
    private static final String GALIO_TAUNT = "Gatekeeper Galio: You cannot run away from me, I am going to smash you!!!";

    private final PrintStream out;

    public ConsoleView(PrintStream out) {
        this.out = Objects.requireNonNull(out);
    }

    @Override
    public void show(GameEvent event) {
        switch (event) {
            case GameEvent.SessionStarted started -> banner();
            case GameEvent.RunStarted started -> {
                HeroStatus hero = started.hero();
                say("A new run begins. You enter the den with %d HP and %s.", hero.hp(), potions(hero.healthPotions(), "health"));
            }
            case GameEvent.FloorEntered floor -> {
                say("");
                say("=============== Floor %d ===============", floor.floor());
                if (floor.bossFloor()) {
                    say("You feel it: Gatekeeper Galio waits at the end of this floor.");
                }
            }
            case GameEvent.EncounterStarted started -> encounterStarted(started);
            case GameEvent.GalioEmpowered empowered ->
                say("  You are not worthy of Galio's presence. He grows stronger. (%d servant%s met, +%d HP)",
                        empowered.servantsMet(), empowered.servantsMet() == 1 ? "" : "s",
                        Balance.GALIO_HP_PER_SERVANT * empowered.servantsMet());
            case GameEvent.TurnStarted turn -> status(turn.hero(), turn.enemy());
            case GameEvent.Exchanged exchange -> {
                String rage = exchange.strike().raging() ? " Rage doubled it!" : "";
                say("  > You strike %s for %d damage.%s", the(exchange.enemy()), exchange.strike().damage(), rage);
                say("  > You received %d in retaliation.", exchange.damageTaken());
            }
            case GameEvent.HealthPotionDrunk drink -> say("  > You drink a health potion, healing yourself for %d. You now have %d HP and %s.",
                    drink.restored(), drink.hero().hp(), potions(drink.hero().healthPotions(), "health"));
            case GameEvent.RagePotionDrunk drink -> say("  > You drink a rage potion. Your next %d strike%s deal double damage.",
                    drink.hero().rageCharges(), drink.hero().rageCharges() == 1 ? "" : "s");
            case GameEvent.ActionRefused refused -> say(refusal(refused.reason()));
            case GameEvent.Fled fled -> say("  You ran away from %s!%s", the(fled.enemy()),
                    fled.enemy().kind() == EnemyKind.ONE_HIT_MONK
                            ? " Which was the right thing to do, trust me." : "");
            case GameEvent.BegAnswered answer -> {
                if (answer.mercy()) {
                    say("  > Galio has mercy after all, he didn't smash you, that's a relief!");
                    say("  > You leave the den with grateful eyes.");
                } else {
                    say("  > He smashed you to pieces in cold blood. Galio has no mercy for insects such as you!");
                }
            }
            case GameEvent.HeroSlain slain -> say(deathLine(slain.killer()));
            case GameEvent.EnemyDefeated defeated -> {
                say("  # You defeated %s! +%d gold (run total: %d) #", the(defeated.enemy()), defeated.gold(), defeated.runGold());
                say("  # You have %d HP left. #", defeated.hero().hp());
            }
            case GameEvent.LootFound found -> say("  # %s dropped %s! You now have %s and %s. #",
                    capitalized(the(found.enemy())), describe(found.loot()),
                    potions(found.hero().healthPotions(), "health"), potions(found.hero().ragePotions(), "rage"));
            case GameEvent.FloorCleared cleared -> {
                say(RULE);
                say("Floor %d cleared. You carry %d gold and have %d/%d HP.",
                        cleared.floor(), cleared.runGold(), cleared.hero().hp(), cleared.hero().maxHp());
            }
            case GameEvent.Descended descended -> say(descended.afterGalio()
                    ? "You continue your adventure even after defeating Gatekeeper Galio, impressive!"
                    : "You continue your adventure!");
            case GameEvent.RunEnded ended -> runEnded(ended.result(), ended.bestBanked());
            case GameEvent.SessionEnded ended -> credits();
        }
    }

    private void banner() {
        say("###################################################");
        say("#              Welcome to Galio's Den!            #");
        say("###################################################");
    }

    private void encounterStarted(GameEvent.EncounterStarted started) {
        say(RULE);
        say("Floor %d, encounter %d of 5 (depth %d)", started.progress().floor(), started.progress().encounter(), started.progress().depth());
        EnemyStatus enemy = started.enemy();
        switch (enemy.kind()) {
            case GATEKEEPER_GALIO -> {
                say("  # Gatekeeper Galio blocks the way out! #");
                say("  " + GALIO_TAUNT);
            }
            case ONE_HIT_MONK -> {
                say("  # An enemy appears: One-Hit Monk #");
                say("  One-Hit Monk: I will become stronger. Btw.. today is discount day.");
            }
            case GOLD_RAT -> say("  # An enemy appears: Gold Rat. It glitters: three times the gold! #");
            case COMMON, SERVANT_OF_GALIO -> say("  # An enemy appears: %s #", enemy.name());
        }
    }

    /** "the Ghoul", but plain "Gatekeeper Galio": he is a name, not a creature. */
    private static String the(EnemyStatus enemy) {
        return enemy.isBoss() ? enemy.name() : "the " + enemy.name();
    }

    private static String capitalized(String text) {
        return text.isEmpty() ? text : Character.toUpperCase(text.charAt(0)) + text.substring(1);
    }

    private void status(HeroStatus hero, EnemyStatus enemy) {
        String rage = hero.isRaging()
                ? ", raging for " + hero.rageCharges() + " more strike" + (hero.rageCharges() == 1 ? "" : "s")
                : "";
        say("");
        say("  You: %d/%d HP, %s, %s%s", hero.hp(), hero.maxHp(),
                potions(hero.healthPotions(), "health"), potions(hero.ragePotions(), "rage"), rage);
        say("  %s: %d/%d HP, hits %s", enemy.name(), enemy.hp(), enemy.maxHp(), hits(enemy.attack()));
    }

    private static String hits(Range attack) {
        return attack.min() == attack.max() ? Integer.toString(attack.min()) : attack.toString();
    }

    private static String refusal(Refusal reason) {
        return switch (reason) {
            case NO_HEALTH_POTION -> "  > You are out of health potions. Defeat enemies for a chance to find one!";
            case ALREADY_FULL_HEALTH -> "  > You are already at full health. The potion stays in your bag.";
            case NO_RAGE_POTION -> "  > You have no rage potions. Some enemies drop them.";
            case CANNOT_FLEE_GALIO -> "  " + GALIO_TAUNT;
            case ONLY_GALIO_HEARS_BEGGING -> "  > Only Gatekeeper Galio listens to begging. This one just wants to fight.";
        };
    }

    private static String deathLine(EnemyStatus killer) {
        return switch (killer.kind()) {
            case GATEKEEPER_GALIO -> "  > He broke you too, like the other knights who tried to overcome his glory. You are too weak to go on.";
            case ONE_HIT_MONK -> "  > One hit was all it took. Not a weak mind but a weak body, I suppose.";
            case COMMON, GOLD_RAT, SERVANT_OF_GALIO ->
                "  > You have been destroyed, you took more damage than you could endure. You don't exist anymore.";
        };
    }

    private void runEnded(RunResult result, int bestBanked) {
        say(RULE);
        switch (result.outcome()) {
            case ESCAPED -> say("You escaped the den with %d gold after %d encounters. It is banked.", result.gold(), result.depth());
            case FALLEN -> {
                say("You fell on floor %d after %d encounters.", result.floor(), result.depth());
                say("# No loot for whom does not exist. (%d gold lost) #", result.gold());
            }
        }
        say("Best banked score: %d", bestBanked);
    }

    private void credits() {
        say("");
        say("\t########################");
        say("\t#  THANKS FOR PLAYING  #");
        say("\t########################");
        say("\tGame created by: Egecan Aktan");
    }

    private static String describe(Loot loot) {
        List<String> items = new ArrayList<>();
        if (loot.healthPotions() > 0) {
            items.add(loot.healthPotions() == 1 ? "a health potion" : loot.healthPotions() + " health potions");
        }
        if (loot.ragePotions() > 0) {
            items.add(loot.ragePotions() == 1 ? "a rage potion" : loot.ragePotions() + " rage potions");
        }
        return String.join(" and ", items);
    }

    private static String potions(int count, String kind) {
        return count + " " + kind + " potion" + (count == 1 ? "" : "s");
    }

    private void say(String format, Object... args) {
        out.println(args.length == 0 ? format : String.format(Locale.ROOT, format, args));
    }
}
