import { LabelSheetSpec } from '../interfaces/label-format.interface';
import { computeLabelSheetLayout, toRollPageSpec } from './label-sheet-layout.util';

const a4: LabelSheetSpec = {
  paperWidth: 210,
  paperHeight: 297,
  labelWidth: 63.5,
  labelHeight: 38.1,
  columns: 3,
  horizontalSpacing: 2.5,
  verticalSpacing: 0,
  marginTop: 15.15,
  marginRight: 7.25,
  marginBottom: 15.15,
  marginLeft: 7.25,
};

const letter: LabelSheetSpec = {
  paperWidth: 216,
  paperHeight: 279,
  labelWidth: 33,
  labelHeight: 18,
  columns: 6,
  horizontalSpacing: 2,
  verticalSpacing: 0,
  marginTop: 12.7,
  marginRight: 4,
  marginBottom: 12.7,
  marginLeft: 4,
};

/** System roll as first seeded: a 300 mm page that drifted off the gaps. */
const legacyRoll: LabelSheetSpec = {
  paperWidth: 107,
  paperHeight: 300,
  labelWidth: 33,
  labelHeight: 21.3,
  columns: 3,
  horizontalSpacing: 2,
  verticalSpacing: 2,
  marginTop: 2,
  marginRight: 2,
  marginBottom: 2,
  marginLeft: 2,
};

const customRoll: LabelSheetSpec = {
  paperWidth: 60,
  paperHeight: 1000,
  labelWidth: 50,
  labelHeight: 30,
  columns: 1,
  horizontalSpacing: 0,
  verticalSpacing: 3,
  marginTop: 5,
  marginRight: 5,
  marginBottom: 5,
  marginLeft: 5,
};

describe('computeLabelSheetLayout — sheets', () => {
  it('fits 3 × 7 on A4', () => {
    const layout = computeLabelSheetLayout(a4);
    expect(layout.rows).toBe(7);
    expect(layout.cells.filter((c) => !c.overflows).length).toBe(21);
  });

  it('fits 6 columns on Letter', () => {
    const layout = computeLabelSheetLayout(letter);
    expect(layout.cells.filter((c) => !c.overflows).length).toBe(layout.rows * 6);
    expect(layout.overflowsWidth).toBe(false);
  });
});

describe('toRollPageSpec', () => {
  it.each([
    ['system roll (legacy 300 mm page)', legacyRoll],
    ['system roll (one-row page)', { ...legacyRoll, paperHeight: 21.3, marginTop: 0, marginBottom: 0 }],
    ['custom single-column roll', customRoll],
  ])('%s prints exactly one row per page, flush with the label', (_, spec) => {
    const page = toRollPageSpec(spec);
    const layout = computeLabelSheetLayout(page);

    expect(page.paperHeight).toBe(spec.labelHeight);
    expect(layout.rows).toBe(1);
    expect(layout.cells.every((c) => c.y === 0 && !c.overflows)).toBe(true);
    expect(layout.cells.length).toBe(spec.columns);
  });

  it('keeps the horizontal layout untouched', () => {
    const page = toRollPageSpec(legacyRoll);
    const xs = computeLabelSheetLayout(page).cells.map((c) => c.x);
    expect(xs).toEqual([2, 37, 72]);
    expect(page.paperWidth).toBe(107);
  });
});
