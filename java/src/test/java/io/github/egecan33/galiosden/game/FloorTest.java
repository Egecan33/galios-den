package io.github.egecan33.galiosden.game;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

class FloorTest {

    @Test
    void runStartsOnFloorOneAndDescendsOneAtATime() {
        assertEquals(new Floor(1), Floor.first());
        assertEquals(new Floor(2), Floor.first().next());
        assertEquals(5, Floor.first().encounters());
    }

    @Test
    void bossIsTheFifthEncounterOfEveryThirdFloor() {
        for (int number = 1; number <= 12; number++) {
            Floor floor = new Floor(number);
            boolean bossFloor = number % 3 == 0;
            assertEquals(bossFloor, floor.hasBoss(), "floor " + number);
            for (int encounter = 1; encounter <= 5; encounter++) {
                assertEquals(bossFloor && encounter == 5, floor.isBossEncounter(encounter),
                        "floor " + number + " encounter " + encounter);
            }
        }
    }

    @Test
    void floorOneNeverHasTheBoss() {
        Floor first = Floor.first();
        assertFalse(first.hasBoss());
        assertTrue(IntStream.rangeClosed(1, 5).noneMatch(first::isBossEncounter));
    }

    @Test
    void floorNumbersStartAtOne() {
        assertThrows(IllegalArgumentException.class, () -> new Floor(0));
        assertThrows(IllegalArgumentException.class, () -> Floor.first().isBossEncounter(6));
    }
}
