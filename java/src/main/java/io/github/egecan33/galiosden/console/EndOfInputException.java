package io.github.egecan33.galiosden.console;

/** Standard input closed while the game was waiting for a choice. */
public final class EndOfInputException extends RuntimeException {

    private static final long serialVersionUID = 1L;

    public EndOfInputException() {
        super("input closed while waiting for a choice");
    }
}
