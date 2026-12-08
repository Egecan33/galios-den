package io.github.egecan33.galiosden.bot;

import io.github.egecan33.galiosden.game.GameView;
import io.github.egecan33.galiosden.game.Run;
import io.github.egecan33.galiosden.game.RunOutcome;
import io.github.egecan33.galiosden.game.RunResult;
import io.github.egecan33.galiosden.random.SeededDice;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;

/** Plays seeded runs headless and summarises how the rules treat each bot. */
public final class Simulator {

    private Simulator() {
    }

    /** Plays {@code runs} runs with seeds {@code firstSeed, firstSeed + 1, ...}. */
    public static SimulationReport simulate(BotPlayer.Kind kind, int runs, long firstSeed) {
        if (runs < 1) {
            throw new IllegalArgumentException("simulate at least one run, got " + runs);
        }
        int escaped = 0;
        int best = 0;
        long banked = 0;
        long depth = 0;
        for (int i = 0; i < runs; i++) {
            long seed = firstSeed + i;
            RunResult result = new Run(kind.create(seed), GameView.SILENT, new SeededDice(seed)).play();
            if (result.outcome() == RunOutcome.ESCAPED) {
                escaped++;
            }
            banked += result.bankedGold();
            depth += result.depth();
            best = Math.max(best, result.bankedGold());
        }
        return new SimulationReport(kind.label(), runs, escaped, runs - escaped, banked, depth, best);
    }

    /** The balance report printed by {@code --simulate}: one row per bot. */
    public static String report(int runs, long firstSeed) {
        List<SimulationReport> reports = Arrays.stream(BotPlayer.Kind.values())
                .map(kind -> simulate(kind, runs, firstSeed))
                .toList();
        StringBuilder text = new StringBuilder();
        text.append(String.format(Locale.ROOT, "Galio's Den balance report: %d seeded runs per bot (seeds %d-%d)%n%n",
                runs, firstSeed, firstSeed + runs - 1));
        String row = "%-16s %8s %8s %17s %11s %12s%n";
        text.append(String.format(Locale.ROOT, row, "bot", "escaped", "fallen", "mean banked gold", "mean depth", "best banked"));
        for (SimulationReport report : reports) {
            text.append(String.format(Locale.ROOT, row,
                    report.bot(),
                    String.format(Locale.ROOT, "%.1f%%", report.escapeRate()),
                    String.format(Locale.ROOT, "%.1f%%", report.fallRate()),
                    String.format(Locale.ROOT, "%.1f", report.meanBankedGold()),
                    String.format(Locale.ROOT, "%.2f", report.meanDepth()),
                    report.bestBanked()));
        }
        return text.toString();
    }
}
