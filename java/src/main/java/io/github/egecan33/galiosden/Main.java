package io.github.egecan33.galiosden;

import io.github.egecan33.galiosden.bot.Simulator;
import io.github.egecan33.galiosden.console.ConsolePlayer;
import io.github.egecan33.galiosden.console.ConsoleView;
import io.github.egecan33.galiosden.console.EndOfInputException;
import io.github.egecan33.galiosden.game.Session;
import io.github.egecan33.galiosden.random.SeededDice;
import java.io.InputStream;
import java.io.PrintStream;
import java.nio.charset.StandardCharsets;
import java.util.Scanner;
import java.util.concurrent.ThreadLocalRandom;

/** Entry point: wires the console (or the simulator) to the rules. */
public final class Main {

    private Main() {
    }

    public static void main(String[] args) {
        int status = run(args, System.in, System.out, System.err);
        if (status != 0) {
            System.exit(status);
        }
    }

    static int run(String[] args, InputStream in, PrintStream out, PrintStream err) {
        CliOptions options;
        try {
            options = CliOptions.parse(args);
        } catch (IllegalArgumentException e) {
            err.println("galios-den: " + e.getMessage());
            err.print(CliOptions.USAGE);
            return 2;
        }
        if (options.help()) {
            out.print(CliOptions.USAGE);
            return 0;
        }
        if (options.simulate().isPresent()) {
            out.print(Simulator.report(options.simulate().getAsInt(), options.seed().orElse(1)));
            return 0;
        }
        long seed = options.seed().orElseGet(() -> ThreadLocalRandom.current().nextLong(1, 1_000_000));
        out.println("Seed " + seed + " (replay this den with --seed " + seed + ")");
        ConsolePlayer player = new ConsolePlayer(new Scanner(in, StandardCharsets.UTF_8), out);
        try {
            new Session(player, new ConsoleView(out), new SeededDice(seed)).play();
        } catch (EndOfInputException closed) {
            out.println("Input closed. You slip out of the den and the run is abandoned.");
        }
        return 0;
    }
}
