import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { SetupTask } from '../../interfaces/home.interface';
import { DashboardSetupChecklistComponent } from './dashboard-setup-checklist.component';

describe('DashboardSetupChecklistComponent', () => {
  const tasks: SetupTask[] = [
    { id: 'profileDocument', route: '/profile/profile', done: true },
    { id: 'category', route: '/categories', done: false },
    { id: 'product', route: '/products', done: false },
  ];

  const render = async (inputs: { tasks: SetupTask[]; loading?: boolean; error?: string | null }) => {
    TestBed.configureTestingModule({
      imports: [DashboardSetupChecklistComponent],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideTranslateService()],
    });
    const fixture = TestBed.createComponent(DashboardSetupChecklistComponent);
    fixture.componentRef.setInput('tasks', inputs.tasks);
    fixture.componentRef.setInput('loading', inputs.loading ?? false);
    fixture.componentRef.setInput('error', inputs.error ?? null);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('links only the pending tasks and shows the progress', async () => {
    const el = await render({ tasks });

    const links = [...el.querySelectorAll<HTMLAnchorElement>('.task__action')].map(a => a.getAttribute('href'));
    expect(links).toEqual(['/categories', '/products']);
    expect(el.querySelectorAll('.task--done')).toHaveLength(1);
    expect(el.querySelector('[role="progressbar"]')?.getAttribute('aria-valuenow')).toBe('33');
  });

  it('shows the retry button instead of the list on error', async () => {
    const el = await render({ tasks, error: 'boom' });

    expect(el.querySelector('.tasks')).toBeNull();
    expect(el.querySelector('p-button')).not.toBeNull();
  });
});
