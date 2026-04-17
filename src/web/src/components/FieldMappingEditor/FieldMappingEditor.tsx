import { useCallback } from 'react';
import {
  Table,
  TableHeader,
  TableRow,
  TableHeaderCell,
  TableBody,
  TableCell,
  TableCellLayout,
  Select,
  Badge,
  Switch,
  Text,
  Tooltip,
  makeStyles,
  tokens,
} from '@fluentui/react-components';
import { ArrowRight24Regular, LockClosed16Regular } from '@fluentui/react-icons';
import type { FieldMetadata, FieldMappingEntry, TransformType } from '@/types/mapping';

interface FieldMappingEditorProps {
  sourceFields: FieldMetadata[];
  targetFields: FieldMetadata[];
  mappings: FieldMappingEntry[];
  onChange: (mappings: FieldMappingEntry[]) => void;
}

const TRANSFORM_OPTIONS: { key: TransformType; label: string }[] = [
  { key: 'direct', label: 'Direct copy' },
  { key: 'valueMap', label: 'Value map' },
  { key: 'expression', label: 'Expression' },
  { key: 'constant', label: 'Constant' },
  { key: 'ignore', label: 'Ignore' },
];

const useStyles = makeStyles({
  root: { overflow: 'auto' },
  table: { minWidth: '800px' },
  arrow: { color: tokens.colorNeutralForeground3 },
  typeTag: { fontFamily: 'monospace', fontSize: '11px' },
  mandatoryDot: { color: tokens.colorStatusDangerForeground1, marginLeft: '2px' },
  disabledRow: { opacity: 0.45 },
  targetCell: { display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalS },
  unmapped: { color: tokens.colorNeutralForeground4, fontStyle: 'italic' },
});

export function FieldMappingEditor({
  sourceFields,
  targetFields,
  mappings,
  onChange,
}: FieldMappingEditorProps) {
  const styles = useStyles();

  // Index mappings by source field name for O(1) lookup
  const mappingIndex = new Map(mappings.map((m) => [m.source.name, m]));

  const updateMapping = useCallback(
    (sourceName: string, patch: Partial<FieldMappingEntry>) => {
      const existing = mappingIndex.get(sourceName);
      const sourceField = sourceFields.find((f) => f.name === sourceName)!;

      const updated: FieldMappingEntry = existing
        ? { ...existing, ...patch }
        : {
            id: `fm_${Math.random().toString(36).slice(2, 9)}`,
            source: {
              name: sourceField.name,
              label: sourceField.label,
              dataType: sourceField.dataType,
              isKey: sourceField.isPrimaryKey,
              isMandatory: sourceField.isMandatory,
            },
            target: { name: '', isKey: false, isMandatory: false },
            transformType: 'direct',
            enabled: true,
            ...patch,
          };

      const next = mappings.filter((m) => m.source.name !== sourceName);
      // Only keep in the list if a target is actually selected or it's being toggled off
      if (updated.target.name || patch.enabled === false) {
        next.push(updated);
      }
      onChange(next);
    },
    [mappings, mappingIndex, sourceFields, onChange],
  );

  const setTarget = (sourceName: string, targetName: string) => {
    const targetField = targetFields.find((f) => f.name === targetName);
    updateMapping(sourceName, {
      target: targetField
        ? {
            name: targetField.name,
            label: targetField.label,
            dataType: targetField.dataType,
            isKey: targetField.isPrimaryKey,
            isMandatory: targetField.isMandatory,
          }
        : { name: '', isKey: false, isMandatory: false },
    });
  };

  const setTransform = (sourceName: string, transformType: TransformType) => {
    updateMapping(sourceName, { transformType });
  };

  const toggleEnabled = (sourceName: string, enabled: boolean) => {
    updateMapping(sourceName, { enabled });
  };

  return (
    <div className={styles.root}>
      <Table className={styles.table} size="small">
        <TableHeader>
          <TableRow>
            <TableHeaderCell style={{ width: 220 }}>Source Field (F&O)</TableHeaderCell>
            <TableHeaderCell style={{ width: 80 }}>Type</TableHeaderCell>
            <TableHeaderCell style={{ width: 32 }} />
            <TableHeaderCell style={{ width: 220 }}>Target Field (Dataverse)</TableHeaderCell>
            <TableHeaderCell style={{ width: 140 }}>Transform</TableHeaderCell>
            <TableHeaderCell style={{ width: 60 }}>Active</TableHeaderCell>
          </TableRow>
        </TableHeader>

        <TableBody>
          {sourceFields.map((field) => {
            const mapping = mappingIndex.get(field.name);
            const isMapped = !!mapping?.target.name;
            const isEnabled = mapping?.enabled ?? true;

            return (
              <TableRow
                key={field.name}
                className={!isEnabled ? styles.disabledRow : undefined}
              >
                {/* Source field */}
                <TableCell>
                  <TableCellLayout>
                    <Text weight={field.isPrimaryKey ? 'semibold' : 'regular'}>
                      {field.label ?? field.name}
                      {field.isMandatory && (
                        <span className={styles.mandatoryDot} title="Required">*</span>
                      )}
                      {field.isPrimaryKey && (
                        <Tooltip content="Primary key" relationship="label">
                          <LockClosed16Regular style={{ marginLeft: 4, verticalAlign: 'middle' }} />
                        </Tooltip>
                      )}
                    </Text>
                    <Text size={100} className={styles.typeTag} style={{ color: tokens.colorNeutralForeground3 }}>
                      {field.name}
                    </Text>
                  </TableCellLayout>
                </TableCell>

                {/* Source type */}
                <TableCell>
                  <Badge appearance="tint" color="informative" size="small">
                    {field.dataType}
                  </Badge>
                </TableCell>

                {/* Arrow */}
                <TableCell>
                  <ArrowRight24Regular className={styles.arrow} />
                </TableCell>

                {/* Target field dropdown */}
                <TableCell>
                  <Select
                    size="small"
                    value={mapping?.target.name ?? ''}
                    onChange={(_, d) => setTarget(field.name, d.value)}
                  >
                    <option value="">— not mapped —</option>
                    {targetFields.map((tf) => (
                      <option key={tf.name} value={tf.name}>
                        {tf.label ?? tf.name} ({tf.dataType})
                      </option>
                    ))}
                  </Select>
                </TableCell>

                {/* Transform type */}
                <TableCell>
                  <Select
                    size="small"
                    value={mapping?.transformType ?? 'direct'}
                    disabled={!isMapped}
                    onChange={(_, d) => setTransform(field.name, d.value as TransformType)}
                  >
                    {TRANSFORM_OPTIONS.map((o) => (
                      <option key={o.key} value={o.key}>{o.label}</option>
                    ))}
                  </Select>
                </TableCell>

                {/* Enabled toggle */}
                <TableCell>
                  <Switch
                    checked={isEnabled}
                    disabled={!isMapped}
                    onChange={(_, d) => toggleEnabled(field.name, d.checked)}
                  />
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </div>
  );
}
