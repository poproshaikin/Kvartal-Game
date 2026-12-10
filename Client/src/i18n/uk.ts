// Texts live on the client; the simulation only sends identifiers.
export const uk = {
  headquarters: 'Штаб',
  pump: 'Колонка',
  site: 'Пункт',
  resources: { water: 'вода' } as Record<string, string>,
  worker: 'Носій',
  carries: 'несе',
  walking: 'іде по вантаж',
  idle: {
    NoAssignments: 'без справи',
    NoTarget: 'нема куди складати',
    EnoughStock: 'запасу досить',
    SourceEmpty: 'на джерелі порожньо',
    NoPath: 'нема дороги',
  } as Record<string, string>,
};
