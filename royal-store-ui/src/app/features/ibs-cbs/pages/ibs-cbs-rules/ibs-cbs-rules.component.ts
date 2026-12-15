import { ChangeDetectionStrategy, Component, computed, inject, OnDestroy, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { MessageModule } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TaxProfileTemplateFacade } from '@app/core/tax-profile-template/facade/tax-profile-template.facade';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { PageGuideComponent } from '@app/shared/components/page-guide/page-guide.component';
import { IbsCbsRuleFormComponent } from '../../components/ibs-cbs-rule-form/ibs-cbs-rule-form.component';
import { IbsCbsFacade } from '../../facade/ibs-cbs.facade';
import { FiscalOperation, IbsCbsClassification, IbsCbsRule } from '../../interfaces/ibs-cbs.interface';
import { formatNcm, hasGeneralSaleRule, inOrderOfUse } from '../../utils/ibs-cbs-rule.util';

/** A rule as the table shows it. */
interface RuleRow {
  rule: IbsCbsRule;
  /** 1-based, within the rule's operation: the first one that fits an item is used. */
  position: number;
  ncm: string | null;
  isFullNcm: boolean;
  profileName: string | null;
  /** Undefined when the code is not in force today: until it is replaced, sales go without it. */
  classification: IbsCbsClassification | undefined;
}

/** The store's IBS/CBS rules, in the order they are tried. */
@Component({
  imports: [TableModule, ButtonModule, TagModule, MessageModule, TranslatePipe, PageGuideComponent],
  templateUrl: './ibs-cbs-rules.component.html',
  styleUrl: './ibs-cbs-rules.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IbsCbsRulesComponent implements OnInit, OnDestroy {
  private readonly facade = inject(IbsCbsFacade);
  private readonly taxProfileFacade = inject(TaxProfileTemplateFacade);
  private readonly sidebar = inject(DetailsSidebarService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly translate = inject(TranslateService);

  private readonly profiles = toSignal(this.taxProfileFacade.templates$, { initialValue: [] });
  protected readonly isLoading = this.facade.isLoading;

  protected readonly rows = computed<RuleRow[]>(() =>
    inOrderOfUse(this.facade.rules()).map((rule, index, ordered) => ({
      rule,
      position: index - ordered.findIndex(({ operation }) => operation === rule.operation) + 1,
      ncm: rule.ncmPrefix && formatNcm(rule.ncmPrefix),
      isFullNcm: rule.ncmPrefix?.length === 8,
      profileName:
        this.profiles().find(({ id }) => id === rule.taxProfileTemplateId)?.name ?? null,
      classification: this.facade
        .classifications()
        .find(({ code }) => code === rule.classificationCode),
    })),
  );

  private readonly countByOperation = computed(() => {
    const counts = new Map<FiscalOperation, number>();
    for (const { operation } of this.facade.rules()) {
      counts.set(operation, (counts.get(operation) ?? 0) + 1);
    }
    return counts;
  });

  /** What leaves sales without a cClassTrib, the cause first. */
  protected readonly warning = computed(() => {
    if (!this.facade.isLoaded()) {
      return null;
    }
    if (!this.facade.classifications().length) {
      return 'noTable';
    }
    return hasGeneralSaleRule(this.facade.rules()) ? null : 'noGeneralRule';
  });

  protected ruleCount(operation: FiscalOperation): number {
    return this.countByOperation().get(operation) ?? 0;
  }

  ngOnInit(): void {
    this.facade.load();
    this.taxProfileFacade.loadTemplates();
  }

  protected create(): void {
    this.facade.selectRule(null);
    this.sidebar.openDrawer(IbsCbsRuleFormComponent, {
      title: 'ibsCbs.form.create',
      subtitle: 'ibsCbs.form.subtitle',
      mode: 'create',
    });
  }

  protected edit(rule: IbsCbsRule): void {
    this.facade.selectRule(rule);
    this.sidebar.openDrawer(IbsCbsRuleFormComponent, {
      title: 'ibsCbs.form.edit',
      subtitle: 'ibsCbs.form.subtitle',
      mode: 'edit',
    });
  }

  protected remove(rule: IbsCbsRule, event: Event): void {
    this.confirmationService.confirm({
      target: event.currentTarget as EventTarget,
      message: this.translate.instant('ibsCbs.deleteConfirm'),
      icon: 'pi pi-info-circle',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      acceptLabel: this.translate.instant('ibsCbs.delete'),
      rejectLabel: this.translate.instant('ibsCbs.form.cancel'),
      accept: () => this.facade.deleteRule(rule.id),
    });
  }

  ngOnDestroy(): void {
    this.sidebar.closeDrawer();
  }
}
