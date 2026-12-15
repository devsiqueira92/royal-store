import { daysUntil } from './dashboard.util';

describe('daysUntil', () => {
  const today = new Date(2026, 11, 14, 22, 30);

  it('is zero for today, whatever the hour', () => {
    expect(daysUntil('2026-12-14', today)).toBe(0);
  });

  it('counts calendar days ahead and behind', () => {
    expect(daysUntil('2026-12-21', today)).toBe(7);
    expect(daysUntil('2026-12-10', today)).toBe(-4);
  });

  it('crosses month and year boundaries', () => {
    expect(daysUntil('2027-01-01', today)).toBe(18);
  });
});
