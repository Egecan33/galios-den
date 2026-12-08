package io.github.egecan33.galiosden;

import java.util.OptionalInt;
import java.util.OptionalLong;

/**
 * Command-line flags.
 *
 * @param seed     replays a run; also the first seed of a simulation
 * @param simulate number of seeded runs per bot, for a headless balance report
 */
public record CliOptions(OptionalLong seed, OptionalInt simulate, boolean help) {

    public static final String USAGE = """
            Usage: ./gradlew run --args='[--seed <n>] [--simulate <runs>]'
              --seed <n>         play a reproducible den: the same seed and inputs give the same game
              --simulate <runs>  let each bot play <runs> seeded runs and print a balance report
                                 (seeds start at --seed, default 1)
              --help             show this message
            """;

    public static CliOptions parse(String... args) {
        OptionalLong seed = OptionalLong.empty();
        OptionalInt simulate = OptionalInt.empty();
        boolean help = false;
        for (int i = 0; i < args.length; i++) {
            switch (args[i]) {
                case "--seed" -> seed = OptionalLong.of(parseLong("--seed", valueAfter(args, i++)));
                case "--simulate" -> {
                    long runs = parseLong("--simulate", valueAfter(args, i++));
                    if (runs < 1 || runs > Integer.MAX_VALUE) {
                        throw new IllegalArgumentException("--simulate needs a positive number of runs, got " + runs);
                    }
                    simulate = OptionalInt.of((int) runs);
                }
                case "--help", "-h" -> help = true;
                default -> throw new IllegalArgumentException("unknown argument: " + args[i]);
            }
        }
        return new CliOptions(seed, simulate, help);
    }

    private static String valueAfter(String[] args, int flagIndex) {
        if (flagIndex + 1 >= args.length) {
            throw new IllegalArgumentException(args[flagIndex] + " needs a value");
        }
        return args[flagIndex + 1];
    }

    private static long parseLong(String flag, String value) {
        try {
            return Long.parseLong(value);
        } catch (NumberFormatException e) {
            throw new IllegalArgumentException(flag + " needs a whole number, got '" + value + "'", e);
        }
    }
}
