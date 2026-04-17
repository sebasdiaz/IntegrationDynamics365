import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import {
  Input,
  Spinner,
  MessageBar,
  MessageBarBody,
  DataGrid,
  DataGridHeader,
  DataGridRow,
  DataGridHeaderCell,
  DataGridBody,
  DataGridCell,
  createTableColumn,
  TableCellLayout,
  Badge,
  makeStyles,
  tokens,
  Text,
} from '@fluentui/react-components';
import { Search24Regular } from '@fluentui/react-icons';
import type { EntitySummary } from '@/types/mapping';
import { foApi, foKeys } from '@/api/foMetadata';
import { dvApi, dvKeys } from '@/api/dvMetadata';

interface EntityBrowserProps {
  system: 'FnO' | 'Dataverse';
  selected: EntitySummary | null;
  onSelect: (entity: EntitySummary) => void;
}

const useStyles = makeStyles({
  root: { display: 'flex', flexDirection: 'column', gap: tokens.spacingVerticalM, height: '100%' },
  grid: { flex: 1, overflow: 'auto', border: `1px solid ${tokens.colorNeutralStroke1}`, borderRadius: tokens.borderRadiusMedium },
  selectedRow: { backgroundColor: tokens.colorBrandBackground2 },
  tag: { marginLeft: tokens.spacingHorizontalXS },
});

export function EntityBrowser({ system, selected, onSelect }: EntityBrowserProps) {
  const styles = useStyles();
  const [search, setSearch] = useState('');

  const isFno = system === 'FnO';

  const { data, isLoading, error } = useQuery({
    queryKey: isFno ? foKeys.entities() : dvKeys.entities(),
    queryFn: () => (isFno ? foApi.getEntities() : dvApi.getEntities()),
    staleTime: 30 * 60 * 1000,
  });

  const filtered = data?.filter((e) => {
    if (!search) return true;
    const s = search.toLowerCase();
    return e.name.toLowerCase().includes(s) || (e.label?.toLowerCase().includes(s) ?? false);
  }) ?? [];

  const columns = [
    createTableColumn<EntitySummary>({
      columnId: 'label',
      renderHeaderCell: () => 'Display Name',
      renderCell: (item) => (
        <TableCellLayout>
          {item.label ?? item.name}
          {item.isCustom && (
            <Badge appearance="tint" color="brand" size="small" className={styles.tag}>
              Custom
            </Badge>
          )}
        </TableCellLayout>
      ),
    }),
    createTableColumn<EntitySummary>({
      columnId: 'name',
      renderHeaderCell: () => 'Logical Name',
      renderCell: (item) => (
        <TableCellLayout>
          <Text font="monospace" size={200}>{item.name}</Text>
        </TableCellLayout>
      ),
    }),
  ];

  return (
    <div className={styles.root}>
      <Input
        placeholder={`Search ${isFno ? 'F&O entities' : 'Dataverse tables'}…`}
        value={search}
        onChange={(_, d) => setSearch(d.value)}
        contentBefore={<Search24Regular />}
      />

      {isLoading && <Spinner label="Loading entities…" />}

      {error && (
        <MessageBar intent="error">
          <MessageBarBody>{(error as Error).message}</MessageBarBody>
        </MessageBar>
      )}

      {!isLoading && !error && (
        <div className={styles.grid}>
          <DataGrid
            items={filtered}
            columns={columns}
            getRowId={(item) => item.name}
            selectionMode="single"
            selectedItems={selected ? new Set([selected.name]) : new Set()}
            onSelectionChange={(_, { selectedItems }) => {
              const name = [...selectedItems][0] as string;
              const entity = filtered.find((e) => e.name === name);
              if (entity) onSelect(entity);
            }}
            focusMode="composite"
            size="small"
          >
            <DataGridHeader>
              <DataGridRow>
                {({ renderHeaderCell }) => (
                  <DataGridHeaderCell>{renderHeaderCell()}</DataGridHeaderCell>
                )}
              </DataGridRow>
            </DataGridHeader>
            <DataGridBody<EntitySummary>>
              {({ item, rowId }) => (
                <DataGridRow<EntitySummary>
                  key={rowId}
                  className={selected?.name === item.name ? styles.selectedRow : undefined}
                >
                  {({ renderCell }) => <DataGridCell>{renderCell(item)}</DataGridCell>}
                </DataGridRow>
              )}
            </DataGridBody>
          </DataGrid>
        </div>
      )}

      {!isLoading && filtered.length === 0 && !error && (
        <Text align="center" style={{ padding: '2rem', color: tokens.colorNeutralForeground3 }}>
          No entities found{search ? ` for "${search}"` : ''}.
        </Text>
      )}
    </div>
  );
}
