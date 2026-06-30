export interface CreateWorkOrderRequest {
  customerId: string;
  serviceType: string;
  description: string;
  priority: string;
}

export interface AcceptedResponse {
  workOrderId: string;
  status: string;
  correlationId: string;
  message: string;
}

export interface WorkOrder {
  workOrderId: string;
  customerId: string;
  serviceType: string;
  description: string;
  priority: string;
  status: 'Queued' | 'Processing' | 'Completed' | 'Failed';
  processedBy: string[];
  message?: string;
  correlationId: string;
  createdAtUtc: string;
  processedAtUtc?: string;
}

export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
}
