package io.github.egecan33.galiosden.bot;

import io.github.egecan33.galiosden.game.Player;
import io.github.egecan33.galiosden.random.SeededDice;
import java.util.function.LongFunction;

/**
 * A scripted strategy that plays without a human, for balance simulation. Bots are plain rules of
 * thumb; none of them learns.
 */
public sealed interface BotPlayer extends Player permits CautiousBot, WeightedRandomBot {

    /** The bots the simulator knows, each built fresh for one seeded run. */
    enum Kind {
        CAUTIOUS("cautious", seed -> new CautiousBot()),
        WEIGHTED_RANDOM("weighted-random", seed -> new WeightedRandomBot(new SeededDice(seed ^ Kind.BOT_STREAM_SALT)));

        /** Keeps a bot's own random stream apart from the game's stream for the same seed. */
        private static final long BOT_STREAM_SALT = 0x5EED_B07L;

        private final String label;
        private final LongFunction<BotPlayer> factory;

        Kind(String label, LongFunction<BotPlayer> factory) {
            this.label = label;
            this.factory = factory;
        }

        public String label() {
            return label;
        }

        public BotPlayer create(long seed) {
            return factory.apply(seed);
        }
    }
}
