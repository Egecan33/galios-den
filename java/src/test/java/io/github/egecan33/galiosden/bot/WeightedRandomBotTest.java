package io.github.egecan33.galiosden.bot;

import static io.github.egecan33.galiosden.game.CombatAction.ATTACK;
import static io.github.egecan33.galiosden.game.CombatAction.BEG;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_HEALTH;
import static io.github.egecan33.galiosden.game.CombatAction.DRINK_RAGE;
import static io.github.egecan33.galiosden.game.CombatAction.RUN;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.egecan33.galiosden.domain.Balance;
import io.github.egecan33.galiosden.domain.EnemyKind;
import io.github.egecan33.galiosden.domain.EnemyStatus;
import io.github.egecan33.galiosden.domain.HeroStatus;
import io.github.egecan33.galiosden.game.CombatAction;
import io.github.egecan33.galiosden.game.CombatSnapshot;
import io.github.egecan33.galiosden.game.Progress;
import io.github.egecan33.galiosden.random.SeededDice;
import java.util.EnumSet;
import java.util.List;
import java.util.Set;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

class WeightedRandomBotTest {

    private static CombatSnapshot snapshot(HeroStatus hero, List<CombatAction> options) {
        EnemyStatus enemy = new EnemyStatus("Wisp", EnemyKind.COMMON, 40, 40, Balance.commonAttack(1));
        return new CombatSnapshot(new Progress(1, 1, 1), hero, enemy, Balance.heroAttack(1), options);
    }

    @Test
    void firstChoiceNeedsNoHistory() {
        // v1's LearningAI drew from nextInt(0) on a fresh file and crashed.
        CombatSnapshot snapshot = snapshot(new HeroStatus(100, 100, 3, 0, 0), List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN));
        CombatAction first = new WeightedRandomBot(new SeededDice(1)).chooseAction(snapshot);
        assertTrue(snapshot.options().contains(first));
    }

    @Test
    void neverPicksAnActionTheRulesWouldRefuse() {
        WeightedRandomBot bot = new WeightedRandomBot(new SeededDice(8));
        CombatSnapshot fullHpNoRage = snapshot(new HeroStatus(100, 100, 3, 0, 0), List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN));
        Set<CombatAction> seen = EnumSet.noneOf(CombatAction.class);
        IntStream.range(0, 2_000).forEach(i -> seen.add(bot.chooseAction(fullHpNoRage)));
        assertEquals(EnumSet.of(ATTACK, RUN), seen);
    }

    @Test
    void usesEveryOfferedActionItCanTake() {
        WeightedRandomBot bot = new WeightedRandomBot(new SeededDice(9));
        CombatSnapshot vsGalio = snapshot(new HeroStatus(50, 100, 1, 1, 0), List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, BEG));
        Set<CombatAction> seen = EnumSet.noneOf(CombatAction.class);
        IntStream.range(0, 2_000).forEach(i -> seen.add(bot.chooseAction(vsGalio)));
        assertEquals(EnumSet.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, BEG), seen);
        assertFalse(seen.contains(RUN));
    }

    @Test
    void sameSeedSameChoices() {
        CombatSnapshot snapshot = snapshot(new HeroStatus(60, 100, 2, 1, 0), List.of(ATTACK, DRINK_HEALTH, DRINK_RAGE, RUN));
        WeightedRandomBot a = new WeightedRandomBot(new SeededDice(77));
        WeightedRandomBot b = new WeightedRandomBot(new SeededDice(77));
        assertEquals(IntStream.range(0, 100).mapToObj(i -> a.chooseAction(snapshot)).toList(),
                IntStream.range(0, 100).mapToObj(i -> b.chooseAction(snapshot)).toList());
    }
}
