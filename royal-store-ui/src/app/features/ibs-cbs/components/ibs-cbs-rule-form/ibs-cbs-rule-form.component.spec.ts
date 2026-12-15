import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, Subject } from 'rxjs';
import { TaxProfileTemplateFacade } from '@app/core/tax-profile-template/facade/tax-profile-template.facade';
import { IbptTaxFacade } from '@app/core/ibpt-tax/facade/ibpt-tax.facade';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { IbsCbsFacade } from '../../facade/ibs-cbs.facade';
import { IbsCbsClassification, IbsCbsRule } from '../../interfaces/ibs-cbs.interface';
import { IbsCbsRuleFormComponent } from './ibs-cbs-rule-form.component';

const classification = (code: string): IbsCbsClassification => ({
  code,
  cstCode: code.slice(0, 3),
  name: `Nome ${code}`,
  description: 'Texto',
  ibsReduction: 0,
  cbsReduction: 0,
  legalReference: null,
  effectiveEnd: null,
});

describe('IbsCbsRuleFormComponent', () => {
  const selectedRule = signal<IbsCbsRule | null>(null);
  const saved$ = new Subject<void>();
  const facade = {
    selectedRule,
    isSaving: signal(false),
    rules: signal<IbsCbsRule[]>([]),
    csts: signal([{ code: '000', description: 'A' }, { code: '200', description: 'B' }]),
    classifications: signal(['000001', '200001', '200002'].map(classification)),
    saved$,
    saveRule: vi.fn(),
  };
  const drawer = { closeDrawer: vi.fn() };

  // The fields are covered by the browser; here, what they do to each other and what is sent.
  const render = async (rule: IbsCbsRule | null) => {
    selectedRule.set(rule);
    const fixture = TestBed.createComponent(IbsCbsRuleFormComponent);
    await fixture.whenStable();
    const form = fixture.componentInstance as unknown as {
      form: IbsCbsRuleFormComponent['form'];
      classificationOptions: () => { code: string }[];
      submit: () => void;
    };
    return { form: form.form, codes: () => form.classificationOptions().map(o => o.code), submit: () => form.submit() };
  };

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideTranslateService(),
        { provide: IbsCbsFacade, useValue: facade },
        { provide: TaxProfileTemplateFacade, useValue: { templates$: of([]) } },
        { provide: IbptTaxFacade, useValue: { results$: of([]), search: vi.fn(), clear: vi.fn() } },
        { provide: DetailsSidebarService, useValue: drawer },
      ],
    });
  });

  it('keeps the CST and the cClassTrib together', async () => {
    const { form, codes } = await render(null);
    expect(codes()).toEqual(['000001', '200001', '200002']);

    form.controls.classificationCode.setValue('200001');
    expect([form.value.cst, codes()]).toEqual(['200', ['200001', '200002']]);

    form.controls.cst.setValue('000');
    expect([form.value.classificationCode, codes()]).toEqual([null, ['000001']]);
  });

  it('creates with digits only and closes once saved', async () => {
    const { form, submit } = await render(null);
    submit();
    form.patchValue({ ncmPrefix: '6', classificationCode: '000001' });
    submit();
    expect(facade.saveRule).not.toHaveBeenCalled();

    form.patchValue({ ncmPrefix: '6109.10.00' });
    submit();
    expect(facade.saveRule).toHaveBeenCalledExactlyOnceWith(null, {
      operation: 'sale',
      taxProfileTemplateId: null,
      ncmPrefix: '61091000',
      classificationCode: '000001',
    });
    expect(drawer.closeDrawer).not.toHaveBeenCalled();
    saved$.next();
    expect(drawer.closeDrawer).toHaveBeenCalledOnce();
  });

  it('refuses the conditions another rule already has, and not its own', async () => {
    const rule: IbsCbsRule = { id: '1', operation: 'sale', taxProfileTemplateId: null, ncmPrefix: '6109', classificationCode: '000001' };
    facade.rules.set([rule]);

    const { form, submit } = await render(null);
    form.patchValue({ ncmPrefix: '61.09', classificationCode: '200001' });
    submit();
    expect(facade.saveRule).not.toHaveBeenCalled();

    (await render(rule)).submit();
    expect(facade.saveRule).toHaveBeenCalledOnce();
    facade.rules.set([]);
  });

  it('edits the rule, whose code may have left the table', async () => {
    const rule: IbsCbsRule = {
      id: '42',
      operation: 'gift',
      taxProfileTemplateId: null,
      ncmPrefix: '6109',
      classificationCode: '200009',
    };
    const { form, codes, submit } = await render(rule);
    expect(codes()).toEqual(['200009', '200001', '200002']);

    form.patchValue({ classificationCode: '200002' });
    submit();
    const { id, ...request } = rule;
    expect(facade.saveRule).toHaveBeenCalledWith(id, { ...request, classificationCode: '200002' });
  });
});
