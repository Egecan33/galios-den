package io.github.egecan33.galiosden.bot;

/**
 * Totals of a batch of simulated runs by one bot.
 *
 * @param totalBanked banked gold summed over all runs (a fallen run banks 0)
 * @param totalDepth  depth reached summed over all runs
 */
public record SimulationReport(String bot, int runs, int escaped, int fallen, long totalBanked, long totalDepth, int bestBanked) {

    public double escapeRate() {
        return 100.0 * escaped / runs;
    }

    public double fallRate() {
        return 100.0 * fallen / runs;
    }

    public double meanBankedGold() {
        return (double) totalBanked / runs;
    }

    public double meanDepth() {
        return (double) totalDepth / runs;
    }
}
