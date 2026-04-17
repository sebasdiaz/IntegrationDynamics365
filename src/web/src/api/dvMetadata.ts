import { api } from './client';
import type { EntitySummary, FieldMetadata } from '@/types/mapping';

export const dvApi = {
  getEntities(search?: string): Promise<EntitySummary[]> {
    const q = search ? `?search=${encodeURIComponent(search)}` : '';
    return api.get<EntitySummary[]>(`/dv/entities${q}`);
  },

  getFields(logicalName: string): Promise<FieldMetadata[]> {
    return api.get<FieldMetadata[]>(`/dv/entities/${encodeURIComponent(logicalName)}/fields`);
  },
};

// React Query keys
export const dvKeys = {
  entities: (search?: string) => ['dv', 'entities', search ?? ''] as const,
  fields: (name: string) => ['dv', 'entities', name, 'fields'] as const,
};
