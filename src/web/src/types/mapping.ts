// Mirrors Models in src/api — keep in sync with C# classes

export interface EntitySummary {
  name: string;
  label: string | null;
  publicName: string | null;
  isCustom: boolean;
}

export interface FieldMetadata {
  name: string;
  label: string | null;
  dataType: string;
  maxLength: number | null;
  isMandatory: boolean;
  isPrimaryKey: boolean;
  isPrimaryName: boolean;
  isReadOnly: boolean;
  optionSetName: string | null;
}

export type TransformType = 'direct' | 'valueMap' | 'expression' | 'constant' | 'ignore';

export interface FieldRef {
  name: string;
  label?: string | null;
  dataType?: string | null;
  maxLength?: number | null;
  isKey: boolean;
  isMandatory: boolean;
}

export interface FieldMappingEntry {
  id: string;
  source: FieldRef;
  target: FieldRef;
  transformType: TransformType;
  transformExpression?: string | null;
  valueMap?: Record<string, unknown> | null;
  notes?: string | null;
  enabled: boolean;
}

export interface EnvironmentRef {
  systemType: 'FnO' | 'Dataverse';
  environmentId: string;
  environmentUrl: string;
  entityType: string;
  entityName: string;
  entityLabel?: string | null;
}

export interface ChangeLogEntry {
  version: number;
  changedBy?: string | null;
  changedAt: string;
  summary?: string | null;
}

export interface MappingMetadata {
  createdBy?: string | null;
  createdAt: string;
  modifiedBy?: string | null;
  modifiedAt: string;
  version: number;
  changeLog: ChangeLogEntry[];
}

export type MappingStatus = 'draft' | 'active' | 'archived';

export interface MappingDocument {
  id: string;
  schemaVersion: string;
  displayName: string;
  description?: string | null;
  status: MappingStatus;
  tags: string[];
  source: EnvironmentRef;
  target: EnvironmentRef;
  fieldMappings: FieldMappingEntry[];
  syncConfig: null;
  metadata: MappingMetadata;
}

export type CreateMappingPayload = Omit<MappingDocument, 'id' | 'metadata'>;
