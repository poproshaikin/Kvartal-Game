// Everything about how the game looks. Save the file and the page updates itself.
// "Scale" is zoom in screen pixels per meter: bigger means closer.

export const theme = {
  ground: 0x171a1f,

  areas: {
    water: 0x1d3f5e,
    forest: 0x1b2f22,
    bushes: 0x1d3024,
    park: 0x1e3125,
    grass: 0x1d2a23,
    sand: 0x302e28,
    // Small things stay close to the ground color so they do not speckle the map.
    pitch: 0x1f2d27,
    playground: 0x202328,
    parking: 0x1e2126,
    construction: 0x22211f,
    offmap: 0x0f1114,
  } as Record<string, number>,

  // Cool, so that buildings read apart from the warm roads.
  building: { color: 0x3b4456, minScale: 0.12 },

  roads: {
    colors: {
      arterial: 0x948466,
      main: 0x7a6e58,
      street: 0x555047,
      driveway: 0x292c31,
      footway: 0x2b2e32,
      steps: 0x2b2e32,
    } as Record<string, number>,
    unknown: 0x3a3c40,
    // Zoom from which the small ones appear.
    drivewayMinScale: 0.25,
    footwayMinScale: 1.2,
  },

  people: {
    color: 0xffc857,
    radiusMeters: 1,
    // Zoomed out, people stay visible as dots of this size.
    minRadiusPixels: 2.5,
  },
};
