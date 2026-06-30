import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import { AcceptedResponse, CreateWorkOrderRequest, WorkOrder } from './work-order.models';

@Injectable({ providedIn: 'root' })
export class WorkOrderApiService {
  constructor(private readonly http: HttpClient) {}

  createWorkOrder(request: CreateWorkOrderRequest, correlationId: string): Observable<AcceptedResponse> {
    return this.http.post<AcceptedResponse>(
      `${environment.apiBaseUrl}/work-orders`,
      request,
      { headers: new HttpHeaders({ 'X-Correlation-ID': correlationId }) }
    );
  }

  listWorkOrders(): Observable<WorkOrder[]> {
    return this.http.get<WorkOrder[]>(`${environment.apiBaseUrl}/work-orders`);
  }
}
