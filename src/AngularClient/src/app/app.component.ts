import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { interval, startWith, Subscription, switchMap } from 'rxjs';
import { WorkOrderApiService } from './work-order-api.service';
import { AcceptedResponse, ApiProblem, WorkOrder } from './work-order.models';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [FormsModule, DatePipe],
  template: `
    <main class="shell">
      <section class="hero">
        <p class="eyebrow">Asynchronous Messaging Demo</p>
        <h1>Work Order Queue</h1>
        <p>
          A work order is dropped on a message queue and answered instantly. The
          Integration Service processes it later and reports the result back.
        </p>
      </section>

      <section class="card">
        <h2>Create work order</h2>
        <div class="demo-ids">
          <strong>Presets:</strong>
          <button type="button" (click)="usePreset('HVAC repair', 'Normal')">Standard</button>
          <button type="button" (click)="usePreset('Emergency leak', 'High')">High priority</button>
          <button type="button" (click)="usePreset('FAIL-ERP sync', 'Normal')">Force failure</button>
        </div>

        <label for="customerId">Customer ID</label>
        <input id="customerId" [(ngModel)]="customerId" maxlength="64" placeholder="CUST-1001" />

        <div class="grid-2">
          <div>
            <label for="serviceType">Service type</label>
            <input id="serviceType" [(ngModel)]="serviceType" maxlength="100" placeholder="HVAC repair" />
          </div>
          <div>
            <label for="priority">Priority</label>
            <select id="priority" [(ngModel)]="priority">
              <option value="Normal">Normal</option>
              <option value="High">High</option>
            </select>
          </div>
        </div>

        <label for="description">Description</label>
        <textarea id="description" [(ngModel)]="description" maxlength="1000" rows="3"
          placeholder="No cooling from upstairs unit"></textarea>

        <button class="primary" type="button"
          [disabled]="submitting || !customerId.trim() || !serviceType.trim()"
          (click)="submit()">
          {{ submitting ? 'Queuing…' : 'Queue work order' }}
        </button>

        @if (accepted) {
          <div class="success" role="status">
            Work order <strong>{{ accepted.workOrderId }}</strong> was accepted and queued.
            The API responded immediately while processing continues in the background.
            <small>Correlation ID: {{ accepted.correlationId }}</small>
          </div>
        }

        @if (errorMessage) {
          <div class="error" role="alert">
            <strong>{{ errorTitle }}</strong>
            <span>{{ errorMessage }}</span>
          </div>
        }
      </section>

      <section class="card">
        <h2>Live work order status</h2>
        <p class="muted">Auto-refreshing every 2 seconds — watch Queued → Processing → Completed/Failed.</p>

        @if (workOrders.length === 0) {
          <p class="muted">No work orders yet. Queue one above.</p>
        } @else {
          <table class="orders">
            <thead>
              <tr>
                <th>Work order</th>
                <th>Customer</th>
                <th>Service</th>
                <th>Priority</th>
                <th>Status</th>
                <th>Processed by</th>
                <th>Queued at</th>
              </tr>
            </thead>
            <tbody>
              @for (wo of workOrders; track wo.workOrderId) {
                <tr>
                  <td class="mono">{{ wo.workOrderId }}</td>
                  <td>{{ wo.customerId }}</td>
                  <td>{{ wo.serviceType }}</td>
                  <td>{{ wo.priority }}</td>
                  <td><span class="badge" [class]="'badge ' + badgeClass(wo)">{{ displayStatus(wo) }}</span></td>
                  <td class="small">{{ wo.processedBy.length ? wo.processedBy.join(', ') : '—' }}</td>
                  <td class="small">{{ wo.createdAtUtc | date:'mediumTime' }}</td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>

      <section class="flow">
        <span>Angular</span><b>→</b><span>Work Order API</span><b>→</b><span>Queue</span><b>→</b>
        <span>Integration Service</span><b>→</b><span>ERP / Billing</span>
      </section>
    </main>
  `,
  styleUrl: '../styles.css'
})
export class AppComponent implements OnInit, OnDestroy {
  customerId = 'CUST-1001';
  serviceType = 'HVAC repair';
  description = 'No cooling from upstairs unit';
  priority = 'Normal';

  workOrders: WorkOrder[] = [];
  accepted?: AcceptedResponse;
  errorTitle = '';
  errorMessage = '';
  submitting = false;

  private pollSubscription?: Subscription;

  constructor(private readonly api: WorkOrderApiService) {}

  ngOnInit(): void {
    this.pollSubscription = interval(2000)
      .pipe(startWith(0), switchMap(() => this.api.listWorkOrders()))
      .subscribe({
        next: (orders) => (this.workOrders = orders),
        error: () => {} // transient API hiccups are ignored; next tick retries
      });
  }

  ngOnDestroy(): void {
    this.pollSubscription?.unsubscribe();
  }

  usePreset(serviceType: string, priority: string): void {
    this.serviceType = serviceType;
    this.priority = priority;
  }

  submit(): void {
    this.accepted = undefined;
    this.clearError();
    this.submitting = true;

    const correlationId = crypto.randomUUID();
    this.api.createWorkOrder({
      customerId: this.customerId.trim(),
      serviceType: this.serviceType.trim(),
      description: this.description.trim(),
      priority: this.priority
    }, correlationId).subscribe({
      next: (response) => {
        this.accepted = response;
        this.submitting = false;
      },
      error: (error: HttpErrorResponse) => {
        const problem = error.error as ApiProblem | null;
        this.errorTitle = problem?.title ?? 'Request failed';
        this.errorMessage = problem?.detail ?? 'The work order could not be queued.';
        this.submitting = false;
      }
    });
  }

  displayStatus(wo: WorkOrder): string {
    return wo.status === 'Queued' ? 'Queued' : wo.status;
  }

  badgeClass(wo: WorkOrder): string {
    return wo.status.toLowerCase();
  }

  private clearError(): void {
    this.errorTitle = '';
    this.errorMessage = '';
  }
}
