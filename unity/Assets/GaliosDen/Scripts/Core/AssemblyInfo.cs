using System.Runtime.CompilerServices;

// The EditMode tests are a separate assembly in Unity and reach a few internal seams of the core
// (setting an item's wear, leaving a body, rolling a pack with a fixed seed).
[assembly: InternalsVisibleTo("GaliosDen.Core.Tests")]
