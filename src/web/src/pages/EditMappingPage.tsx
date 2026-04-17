import { useState, useEffect } from 'react';
import { useParams, useSearchParams, useNavigate } from 'react-router-dom';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  Button,
  Input,
  Field,
  Select,
  Spinner,
  MessageBar,
  MessageBarBody,
  Text,
  Divider,
  makeStyles,
  tokens,
} from '@fluentui/react-components';
import { ArrowLeft24Regular, Save24Regular } from '@fluentui/react-icons';
import { FieldMappingEditor } from '@/components/FieldMappingEditor/FieldMappingEditor';
import type { FieldMappingEntry, MappingDocument, MappingStatus } from '@/types/mapping';
import { foApi, foKeys } from '@/api/foMetadata';
import { dvApi, dvKeys } from '@/api/dvMetadata';
import { mappingsApi, mappingKeys } from '@/api/mappings';

const useStyles = makeStyles({
  root: { display: 'flex', flexDirection: 'column', gap: tokens.spacingVerticalL },
  header: { display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' },
  metaRow: { display: 'grid', gridTemplateColumns: '1fr 1fr auto', gap: tokens.spacingHorizontalL, alignItems: 'end' },
  route: { display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalXS, color: tokens.colorNeutralForeground3 },
});

export function EditMappingPage() {
  const styles = useStyles();
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const envId = searchParams.get('env') ?? '';

  const [displayName, setDisplayName] = useState('');
  const [description, setDescription] = useState('');
  const [status, setStatus] = useState<MappingStatus>('draft');
  const [fieldMappings, setFieldMappings] = useState<FieldMappingEntry[]>([]);

  const { data: mapping, isLoading, error } = useQuery({
    queryKey: mappingKeys.detail(id!),
    queryFn: () => mappingsApi.get(id!, envId),
    enabled: !!id && !!envId,
  });

  // Seed form state when mapping loads
  useEffect(() => {
    if (mapping) {
      setDisplayName(mapping.displayName);
      setDescription(mapping.description ?? '');
      setStatus(mapping.status);
      setFieldMappings(mapping.fieldMappings);
    }
  }, [mapping]);

  const { data: foFields } = useQuery({
    queryKey: foKeys.fields(mapping?.source.entityName ?? ''),
    queryFn: () => foApi.getFields(mapping!.source.entityName),
    enabled: !!mapping,
    staleTime: 30 * 60 * 1000,
  });

  const { data: dvFields } = useQuery({
    queryKey: dvKeys.fields(mapping?.target.entityName ?? ''),
    queryFn: () => dvApi.getFields(mapping!.target.entityName),
    enabled: !!mapping,
    staleTime: 30 * 60 * 1000,
  });

  const updateMutation = useMutation({
    mutationFn: (doc: MappingDocument) => mappingsApi.update(id!, doc),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: mappingKeys.all });
      navigate('/');
    },
  });

  const handleSave = () => {
    if (!mapping) return;
    updateMutation.mutate({
      ...mapping,
      displayName,
      description: description || null,
      status,
      fieldMappings: fieldMappings.filter((m) => m.target.name),
    });
  };

  if (isLoading) return <Spinner label="Loading mapping…" />;

  if (error)
    return (
      <MessageBar intent="error">
        <MessageBarBody>{(error as Error).message}</MessageBarBody>
      </MessageBar>
    );

  if (!mapping) return null;

  return (
    <div className={styles.root}>
      <div className={styles.header}>
        <div>
          <Button
            appearance="subtle"
            icon={<ArrowLeft24Regular />}
            onClick={() => navigate('/')}
            style={{ marginBottom: tokens.spacingVerticalS }}
          >
            Back to mappings
          </Button>
          <Text as="h1" size={700} weight="semibold" block>Edit Mapping</Text>
          <div className={styles.route}>
            <Text size={200} font="monospace">{mapping.source.entityName}</Text>
            <Text size={200}>→</Text>
            <Text size={200} font="monospace">{mapping.target.entityName}</Text>
          </div>
        </div>

        <Button
          appearance="primary"
          icon={<Save24Regular />}
          onClick={handleSave}
          disabled={updateMutation.isPending || !displayName.trim()}
        >
          {updateMutation.isPending ? 'Saving…' : 'Save Changes'}
        </Button>
      </div>

      {/* Metadata fields */}
      <div className={styles.metaRow}>
        <Field label="Mapping name" required>
          <Input value={displayName} onChange={(_, d) => setDisplayName(d.value)} />
        </Field>
        <Field label="Description">
          <Input value={description} onChange={(_, d) => setDescription(d.value)} />
        </Field>
        <Field label="Status">
          <Select value={status} onChange={(_, d) => setStatus(d.value as MappingStatus)}>
            <option value="draft">Draft</option>
            <option value="active">Active</option>
            <option value="archived">Archived</option>
          </Select>
        </Field>
      </div>

      <Divider />

      {/* Field mapping editor */}
      {(!foFields || !dvFields) && <Spinner label="Loading field metadata…" />}

      {foFields && dvFields && (
        <FieldMappingEditor
          sourceFields={foFields}
          targetFields={dvFields}
          mappings={fieldMappings}
          onChange={setFieldMappings}
        />
      )}

      {updateMutation.isError && (
        <MessageBar intent="error">
          <MessageBarBody>{(updateMutation.error as Error).message}</MessageBarBody>
        </MessageBar>
      )}
    </div>
  );
}
