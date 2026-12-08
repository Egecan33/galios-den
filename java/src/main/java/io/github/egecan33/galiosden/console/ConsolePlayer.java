package io.github.egecan33.galiosden.console;

import io.github.egecan33.galiosden.game.CombatAction;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.FloorChoice;
import io.github.egecan33.galiosden.game.FloorSnapshot;
import io.github.egecan33.galiosden.game.Player;
import io.github.egecan33.galiosden.game.RunResult;
import java.io.PrintStream;
import java.util.Objects;
import java.util.Optional;
import java.util.Scanner;
import java.util.function.IntFunction;

/**
 * A human at the keyboard. Prints the numbered menus and re-prompts until it reads a valid number.
 * A known action number that the menu does not list (Run against Galio) is passed on, so the rules
 * can refuse it in character.
 */
public final class ConsolePlayer implements Player {

    private static final String HOW_TO_PLAY = """
            How to play
              The den has floors of 5 encounters. Every third floor ends with Gatekeeper Galio.
              Each turn, type the number of an action and press Enter:
                1  Attack: you and the enemy hit each other at the same moment.
                2  Drink a health potion: heals you, and the enemy does not strike back.
                3  Drink a rage potion: your next 3 strikes deal double damage.
                4  Run: skip the fight, with no gold and no loot. Galio will not let you.
                5  Beg forgiveness (Galio only): mercy or death, a coin flip.
              Kills give gold and sometimes potions. After each floor, descend or escape.
              Escape to bank your gold. Fall, and it is lost: no loot for whom does not exist.
            """;

    private final Scanner in;
    private final PrintStream out;

    public ConsolePlayer(Scanner in, PrintStream out) {
        this.in = Objects.requireNonNull(in);
        this.out = Objects.requireNonNull(out);
    }

    @Override
    public void sessionStarted() {
        out.println(HOW_TO_PLAY);
    }

    @Override
    public CombatAction chooseAction(CombatSnapshot snapshot) {
        out.println("  What will you do?");
        for (CombatAction action : snapshot.options()) {
            out.println("    " + action.number() + ". " + describe(action, snapshot));
        }
        return read(CombatAction::byNumber);
    }

    private static String describe(CombatAction action, CombatSnapshot snapshot) {
        return switch (action) {
            case ATTACK -> action.label() + " (" + snapshot.heroAttack() + (snapshot.hero().isRaging() ? ", doubled by rage" : "") + ")";
            case DRINK_HEALTH -> action.label() + " (" + snapshot.hero().healthPotions() + " left)";
            case DRINK_RAGE -> action.label() + " (" + snapshot.hero().ragePotions() + " left)";
            case RUN, BEG -> action.label();
        };
    }

    @Override
    public FloorChoice chooseAfterFloor(FloorSnapshot snapshot) {
        out.println("  What would you like to do now?");
        String warning = snapshot.nextFloorHasBoss() ? ", where Gatekeeper Galio waits" : "";
        out.println("    1. Descend to floor " + (snapshot.floorCleared() + 1) + warning);
        out.println("    2. Escape and bank your " + snapshot.runGold() + " gold");
        return read(FloorChoice::byNumber);
    }

    @Override
    public boolean playAgain(RunResult last, int bestBanked) {
        out.println("  Enter the den again?");
        out.println("    1. Start a new run");
        out.println("    2. Leave for good");
        return read(number -> number == 1 || number == 2 ? Optional.of(number == 1) : Optional.empty());
    }

    private <T> T read(IntFunction<Optional<T>> parse) {
        while (true) {
            // The prompt ends the line, so piped input (no echo) still gives a readable transcript.
            out.println("  Your choice:");
            if (!in.hasNextLine()) {
                throw new EndOfInputException();
            }
            Optional<T> choice = parseNumber(in.nextLine()).flatMap(parse::apply);
            if (choice.isPresent()) {
                return choice.get();
            }
            out.println("  Invalid choice. Type one of the numbers above.");
        }
    }

    private static Optional<Integer> parseNumber(String line) {
        try {
            return Optional.of(Integer.parseInt(line.strip()));
        } catch (NumberFormatException notANumber) {
            return Optional.empty();
        }
    }
}
