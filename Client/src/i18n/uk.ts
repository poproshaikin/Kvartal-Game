// Texts live on the client; the simulation only sends identifiers.
export const uk = {
  population: 'Населення (K)',
  supplyArea: 'Досяг штабів (R)',
  headquarters: 'Штаб',
  pump: 'Колонка',
  site: 'Пункт',
  resources: { water: 'вода' } as Record<string, string>,
  worker: 'Носій',
  carries: 'несе',
  walking: 'іде по вантаж',
  nearest: 'звідки знайдеться',
  haul: (resource: string, from: string, to: string) => `носити: ${resource}, ${from} → ${to}`,
  deliver: (resource: string, amount: number, to: string) => `віднести: ${resource} ${amount}, → ${to}`,
  lasts: (resource: string, days: string) => `${resource}: на ${days} доби`,
  idle: {
    NoAssignments: 'без справи',
    NoTarget: 'нема куди складати',
    EnoughStock: 'запасу досить',
    SourceEmpty: 'на джерелі порожньо',
    NoPath: 'нема дороги',
    NoRoom: 'склад повний',
  } as Record<string, string>,
};
