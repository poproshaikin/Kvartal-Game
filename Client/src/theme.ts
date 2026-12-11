// Everything about how the game looks. Save the file and the page updates itself.
// "Scale" is zoom in screen pixels per meter: bigger means closer.
// Map colors come from the previous version of the game.

export const theme = {
  // Worn lawns of the yards.
  ground: 0x9fae74,

  areas: {
    water: 0x7fa7cc,
    forest: 0x6f9558,
    bushes: 0x7fa060,
    park: 0x92b46e,
    grass: 0x9cbb74,
    sand: 0xe0cf9c,
    pitch: 0x86b062,
    playground: 0xd8c59a,
    parking: 0xa9a9a6,
    construction: 0xb7a07c,
    railway: 0x9a9878,
    platform: 0xbab4a8,
    offmap: 0x3a3f44,
  } as Record<string, number>,

  buildings: {
    roofs: {
      residential: 0x9a9ba3,
      house: 0x9a7f72,
      school: 0xa58676,
      kindergarten: 0xb08f78,
      public: 0x958aa0,
      commercial: 0x9e8ea6,
      kiosk: 0xc2a678,
      garage: 0x8e9096,
      service: 0xb39e80,
      industrial: 0x8d8d86,
      canopy: 0xb8b8b4,
    } as Record<string, number>,
    unknown: 0x8f8f8f,
    outline: { color: 0x3e3f44, width: 0.2 },
    minScale: 0.12,
  },

  roads: {
    // kerb: the edge around the surface; kerbWidth is added to the road width, meters.
    classes: {
      arterial: { color: 0x7f8081, kerb: 0xcfcec7, kerbWidth: 0.7 },
      main: { color: 0x868687, kerb: 0xcccbc4, kerbWidth: 0.7 },
      street: { color: 0x8f8f8e, kerb: 0xc8c7c0, kerbWidth: 0.7 },
      driveway: { color: 0x9d9d9b, kerb: 0xc4c3bd, kerbWidth: 0.7 },
      footway: { color: 0xcdbfa6, kerb: 0xa49882, kerbWidth: 0.3 },
      steps: { color: 0xbfb19a, kerb: 0x8f846f, kerbWidth: 0.3 },
    } as Record<string, { color: number; kerb: number; kerbWidth: number }>,
    unknown: { color: 0x8f8f8e, kerb: 0xc8c7c0, kerbWidth: 0.7 },
    // Zoom from which things appear.
    drivewayMinScale: 0.25,
    footwayMinScale: 1,
    kerbMinScale: 1,
  },

  sites: {
    headquarters: 0xe8590c,
    other: 0x2f6f8f,
    outline: 0xffffff,
    label: { fontFamily: 'system-ui', fontSize: 13, fill: 0xffffff, stroke: { color: 0x000000, width: 3 }, align: 'center' },
  } as const,

  quarters: {
    outline: { color: 0x5a2d82, width: 4, alpha: 0.8 },
    // Shade grows with residents and is full at this many.
    fill: { color: 0xd6336c, maxAlpha: 0.55, fullAt: 1000 },
    label: { fontFamily: 'system-ui', fontSize: 12, fill: 0xffffff, stroke: { color: 0x5a2d82, width: 3 } },
    minScale: 0.1,
    labelMinScale: 0.35,
  } as const,

  // A quarter where the player has influence.
  influence: { color: 0xff8c1a, minAlpha: 0.15, maxAlpha: 0.75 },

  power: {
    // Substation markers, meters, and the zoom they appear from.
    size: 10,
    minScale: 0.25,
    broken: 0x33363b,
    working: 0xffd43b,
    outline: 0xffffff,
    // Lit quarters.
    window: { color: 0xffe066, alpha: 0.95 },
    glow: { color: 0xfff3bf, alpha: 0.35 },
    // Building classes that stay unlit.
    dark: ['garage', 'service', 'industrial', 'canopy'] as string[],
  },

  // Carts; "beside" is how far from the person pushing, screen pixels.
  vehicles: { body: 0x8d5524, wheel: 0x222222, outline: 0xffffff, beside: 12 },

  // Streets a headquarters supplies; width in meters.
  supplyArea: { color: 0xffa726, width: 3, alpha: 0.65 },

  people: {
    color: 0x2457c5,
    workerColor: 0xe8590c,
    hostileColor: 0x111111,
    selection: 0xffffff,
    // Workers are drawn this many times bigger.
    workerSize: 1.6,
    outline: 0xffffff,
    radiusMeters: 1,
    // Zoomed out, people stay visible as dots of this size.
    minRadiusPixels: 3,
  },
};
