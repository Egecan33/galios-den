using System.Runtime.CompilerServices;

// The EditMode tests are a separate assembly in Unity and reach a few internal seams of the core
// (setting an item's wear, leaving a body, rolling a pack with a fixed seed).
[assembly: InternalsVisibleTo("GaliosDen.Core.Tests")]

// The PlayMode tests reach the same seams to stage what a run would take minutes to bring about:
// a broken item, a shade whose body holds gear, a recovery from that body.
[assembly: InternalsVisibleTo("GaliosDen.Game.Tests")]
