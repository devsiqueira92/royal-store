import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';

import { ZipcodeInputFieldComponent } from './zipcode-input-field.component';

describe('ZipcodeInputFieldComponent', () => {
  let component: ZipcodeInputFieldComponent;
  let fixture: ComponentFixture<ZipcodeInputFieldComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ZipcodeInputFieldComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService({}),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ZipcodeInputFieldComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput(
      'parentForm',
      new FormGroup({ zipCode: new FormControl('') }),
    );
    fixture.componentRef.setInput('controlName', 'zipCode');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
