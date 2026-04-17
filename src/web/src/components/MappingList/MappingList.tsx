import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import {
  DataGrid,
  DataGridHeader,
  DataGridRow,
  DataGridHeaderCell,
  DataGridBody,
  DataGridCell,
  createTableColumn,
  TableCellLayout,
  Badge,
  Button,
  Menu,
  MenuTrigger,
  MenuPopover,
  MenuList,
  MenuItem,
  Dialog,
  DialogTrigger,
  DialogSurface,
  DialogTitle,
  DialogBody,
  DialogActions,
  Text,
  makeStyles,
  tokens,
} from '@fluentui/react-components';
import {
  Edit24Regular,
  Delete24Regular,
  MoreVertical24Regular,
  ArrowRight16Regular,
} from '@fluentui/react-icons';
import type { MappingDocument, MappingStatus } from '@/types/mapping';
import { mappingsApi, mappingKeys } from '@/api/mappings';

interface MappingListProps {
  mappings: MappingDocument[];
}

const STATUS_COLOR: Record<MappingStatus, 'warning' | 'success' | 'subtle'> = {
  draft: 'warning',
  active: 'success',
  archived: 'subtle',
};

const useStyles = makeStyles({
  route: {
    display: 'flex',
    alignItems: 'center',
    gap: tokens.spacingHorizontalXS,
    flexWrap: 'wrap',
  },
  entityName: { fontFamily: 'monospace', fontSize: '12px' },
  date: { color: tokens.colorNeutralForeground3, fontSize: '12px' },
});

export function MappingList({ mappings }: MappingListProps) {
  const styles = useStyles();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [deleteTarget, setDeleteTarget] = useState<MappingDocument | null>(null);

  const deleteMutation = useMutation({
    mutationFn: (m: MappingDocument) =>
      mappingsApi.delete(m.id, m.source.environmentId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: mappingKeys.all });
      setDeleteTarget(null);
    },
  });

  const columns = [
    createTableColumn<MappingDocument>({
      columnId: 'name',
      renderHeaderCell: () => 'Mapping Name',
      renderCell: (item) => (
        <TableCellLayout>
          <Text weight="semibold">{item.displayName}</Text>
          {item.description && (
            <Text size={100} style={{ color: tokens.colorNeutralForeground3 }}>
              {item.description}
            </Text>
          )}
        </TableCellLayout>
      ),
    }),

    createTableColumn<MappingDocument>({
      columnId: 'status',
      renderHeaderCell: () => 'Status',
      renderCell: (item) => (
        <Badge appearance="tint" color={STATUS_COLOR[item.status]} size="medium">
          {item.status}
        </Badge>
      ),
    }),

    createTableColumn<MappingDocument>({
      columnId: 'route',
      renderHeaderCell: () => 'Source → Target',
      renderCell: (item) => (
        <div className={styles.route}>
          <Text className={styles.entityName}>{item.source.entityName}</Text>
          <ArrowRight16Regular />
          <Text className={styles.entityName}>{item.target.entityName}</Text>
        </div>
      ),
    }),

    createTableColumn<MappingDocument>({
      columnId: 'fields',
      renderHeaderCell: () => 'Fields',
      renderCell: (item) => (
        <Text>
          {item.fieldMappings.filter((f) => f.enabled && f.target.name).length} mapped
        </Text>
      ),
    }),

    createTableColumn<MappingDocument>({
      columnId: 'modified',
      renderHeaderCell: () => 'Last Modified',
      renderCell: (item) => (
        <span className={styles.date}>
          {new Date(item.metadata.modifiedAt).toLocaleDateString()}
        </span>
      ),
    }),

    createTableColumn<MappingDocument>({
      columnId: 'actions',
      renderHeaderCell: () => '',
      renderCell: (item) => (
        <Menu>
          <MenuTrigger disableButtonEnhancement>
            <Button
              appearance="subtle"
              icon={<MoreVertical24Regular />}
              aria-label="Actions"
            />
          </MenuTrigger>
          <MenuPopover>
            <MenuList>
              <MenuItem
                icon={<Edit24Regular />}
                onClick={() =>
                  navigate(`/mappings/${item.id}/edit?env=${encodeURIComponent(item.source.environmentId)}`)
                }
              >
                Edit
              </MenuItem>
              <MenuItem
                icon={<Delete24Regular />}
                onClick={() => setDeleteTarget(item)}
              >
                Delete
              </MenuItem>
            </MenuList>
          </MenuPopover>
        </Menu>
      ),
    }),
  ];

  return (
    <>
      <DataGrid items={mappings} columns={columns} getRowId={(m) => m.id} size="small">
        <DataGridHeader>
          <DataGridRow>
            {({ renderHeaderCell }) => (
              <DataGridHeaderCell>{renderHeaderCell()}</DataGridHeaderCell>
            )}
          </DataGridRow>
        </DataGridHeader>
        <DataGridBody<MappingDocument>>
          {({ item, rowId }) => (
            <DataGridRow<MappingDocument>
              key={rowId}
              style={{ cursor: 'pointer' }}
              onClick={() =>
                navigate(`/mappings/${item.id}/edit?env=${encodeURIComponent(item.source.environmentId)}`)
              }
            >
              {({ renderCell }) => <DataGridCell>{renderCell(item)}</DataGridCell>}
            </DataGridRow>
          )}
        </DataGridBody>
      </DataGrid>

      {/* Delete confirmation dialog */}
      <Dialog
        open={!!deleteTarget}
        onOpenChange={(_, s) => { if (!s.open) setDeleteTarget(null); }}
      >
        <DialogSurface>
          <DialogTitle>Delete mapping?</DialogTitle>
          <DialogBody>
            <Text>
              Are you sure you want to delete <strong>{deleteTarget?.displayName}</strong>?
              This action cannot be undone.
            </Text>
          </DialogBody>
          <DialogActions>
            <DialogTrigger disableButtonEnhancement>
              <Button appearance="secondary">Cancel</Button>
            </DialogTrigger>
            <Button
              appearance="primary"
              style={{ background: tokens.colorStatusDangerBackground3 }}
              onClick={() => deleteTarget && deleteMutation.mutate(deleteTarget)}
              disabled={deleteMutation.isPending}
            >
              {deleteMutation.isPending ? 'Deleting…' : 'Delete'}
            </Button>
          </DialogActions>
        </DialogSurface>
      </Dialog>
    </>
  );
}
