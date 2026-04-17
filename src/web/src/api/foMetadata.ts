import { api } from './client';
import type { EntitySummary, FieldMetadata } from '@/types/mapping';

export const foApi = {
  getEntities(search?: string): Promise<EntitySummary[]> {
    const q = search ? `?search=${encodeURIComponent(search)}` : '';
    return api.get<EntitySummary[]>(`/fo/entities${q}`);
  },

  getFields(entityName: string): Promise<FieldMetadata[]> {
    return api.get<FieldMetadata[]>(`/fo/entities/${encodeURIComponent(entityName)}/fields`);
  },
};

// React Query keys
export const foKeys = {
  entities: (search?: string) => ['fo', 'entities', search ?? ''] as const,
  fields: (name: string) => ['fo', 'entities', name, 'fields'] as const,
};
