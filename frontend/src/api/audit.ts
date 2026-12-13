import { http } from './http';
import type { Page } from './pages';

export interface AuditEvent {
    auditId: number;
    userName: string;
    action: string;
    entityType: string;
    entityId: string;
    occurredAt: string;
    ipAddress: string;
    userAgent: string;
    correlationId: string;
    instance: string;
    oldValues: Record<string, unknown> | null;
    newValues: Record<string, unknown> | null;
    reason: string | null;
    result: string;
}

export async function listAudit(params: URLSearchParams, signal?: AbortSignal) {
    const { data } = await http.get<Page<AuditEvent>>('/audit', { params, signal });
    return data;
}
