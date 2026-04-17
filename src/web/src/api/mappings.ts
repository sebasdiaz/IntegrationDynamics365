import { api } from './client';
import type { MappingDocument, CreateMappingPayload } from '@/types/mapping';

export const mappingsApi = {
  list(sourceEnvironmentId?: string, sourceEntityName?: string): Promise<MappingDocument[]> {
    const params = new URLSearchParams();
    if (sourceEnvironmentId) params.set('sourceEnvironmentId', sourceEnvironmentId);
    if (sourceEntityName) params.set('sourceEntityName', sourceEntityName);
    const q = params.size ? `?${params}` : '';
    return api.get<MappingDocument[]>(`/mappings${q}`);
  },

  get(id: string, environmentId: string): Promise<MappingDocument> {
    return api.get<MappingDocument>(`/mappings/${id}?env=${encodeURIComponent(environmentId)}`);
  },

  create(payload: CreateMappingPayload): Promise<MappingDocument> {
    return api.post<MappingDocument>('/mappings', payload);
  },

  update(id: string, doc: MappingDocument): Promise<MappingDocument> {
    return api.put<MappingDocument>(`/mappings/${id}`, doc);
  },

  delete(id: string, environmentId: string): Promise<void> {
    return api.delete(`/mappings/${id}?env=${encodeURIComponent(environmentId)}`);
  },
};

// React Query keys
export const mappingKeys = {
  all: ['mappings'] as const,
  list: (envId?: string, entity?: string) => ['mappings', 'list', envId ?? '', entity ?? ''] as const,
  detail: (id: string) => ['mappings', id] as const,
};
