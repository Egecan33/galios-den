package io.github.egecan33.galiosden.game;

import java.util.ArrayList;
import java.util.List;

/** Test view that keeps every event, so tests can assert on what the rules reported. */
final class RecordingView implements GameView {

    final List<GameEvent> events = new ArrayList<>();

    @Override
    public void show(GameEvent event) {
        events.add(event);
    }

    <T extends GameEvent> List<T> all(Class<T> type) {
        return events.stream().filter(type::isInstance).map(type::cast).toList();
    }

    <T extends GameEvent> T last(Class<T> type) {
        List<T> matching = all(type);
        if (matching.isEmpty()) {
            throw new AssertionError("no " + type.getSimpleName() + " event in " + events);
        }
        return matching.getLast();
    }
}
