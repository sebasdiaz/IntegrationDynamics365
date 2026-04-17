import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button,
  Input,
  Label,
  Spinner,
  MessageBar,
  MessageBarBody,
  Text,
  Field,
  Divider,
  makeStyles,
  tokens,
} from '@fluentui/react-components';
import { ArrowLeft24Regular, ArrowRight24Regular, Checkmark24Regular } from '@fluentui/react-icons';
import { EntityBrowser } from '@/components/EntityBrowser/EntityBrowser';
import { FieldMappingEditor } from '@/components/FieldMappingEditor/FieldMappingEditor';
import type { EntitySummary, FieldMappingEntry } from '@/types/mapping';
import { foApi, foKeys } from '@/api/foMetadata';
import { dvApi, dvKeys } from '@/api/dvMetadata';
import { mappingsApi, mappingKeys } from '@/api/mappings';

const STEPS = ['Select F&O Entity', 'Select Dataverse Table', 'Map Fields'];

const useStyles = makeStyles({
  root: { display: 'flex', flexDirection: 'column', gap: tokens.spacingVerticalL, height: '100%' },
  stepper: { display: 'flex', gap: tokens.spacingHorizontalM, alignItems: 'center' },
  stepItem: { display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalS },
  stepCircle: {
    width: '28px', height: '28px', borderRadius: '50%',
    display: 'flex', alignItems: 'center', justifyContent: 'center',
    fontSize: '13px', fontWeight: 600,
  },
  stepCircleActive: { background: tokens.colorBrandBackground, color: '#fff' },
  stepCircleDone: { background: tokens.colorBrandBackgroundPressed, color: '#fff' },
  stepCircleIdle: { background: tokens.colorNeutralBackground4, color: tokens.colorNeutralForeground3 },
  stepDivider: { flex: 1, height: '1px', background: tokens.colorNeutralStroke1 },
  content: { flex: 1, overflow: 'auto' },
  actions: { display: 'flex', gap: tokens.spacingHorizontalM, justifyContent: 'flex-end', paddingTop: tokens.spacingVerticalM },
  twoPanel: { display: 'grid', gridTemplateColumns: '1fr 1fr', gap: tokens.spacingHorizontalL, height: '500px' },
  panelHeader: { marginBottom: tokens.spacingVerticalS },
  nameRow: { display: 'grid', gridTemplateColumns: '1fr 1fr', gap: tokens.spacingHorizontalL },
});

export function NewMappingPage() {
  const styles = useStyles();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const [step, setStep] = useState(0);
  const [foEntity, setFoEntity] = useState<EntitySummary | null>(null);
  const [dvEntity, setDvEntity] = useState<EntitySummary | null>(null);
  const [displayName, setDisplayName] = useState('');
  const [description, setDescription] = useState('');
  const [fieldMappings, setFieldMappings] = useState<FieldMappingEntry[]>([]);

  const { data: foFields } = useQuery({
    queryKey: foKeys.fields(foEntity?.name ?? ''),
    queryFn: () => foApi.getFields(foEntity!.name),
    enabled: !!foEntity && step === 2,
  });

  const { data: dvFields } = useQuery({
    queryKey: dvKeys.fields(dvEntity?.name ?? ''),
    queryFn: () => dvApi.getFields(dvEntity!.name),
    enabled: !!dvEntity && step === 2,
  });

  const createMutation = useMutation({
    mutationFn: () =>
      mappingsApi.create({
        schemaVersion: '1.0',
        displayName,
        description: description || null,
        status: 'draft',
        tags: [],
        source: {
          systemType: 'FnO',
          environmentId: new URL(import.meta.env.VITE_FO_ENV_ID ?? 'https://fo').hostname,
          environmentUrl: import.meta.env.VITE_FO_ENV_URL ?? '',
          entityType: 'DataEntity',
          entityName: foEntity!.name,
          entityLabel: foEntity!.label,
        },
        target: {
          systemType: 'Dataverse',
          environmentId: new URL(import.meta.env.VITE_DV_ENV_ID ?? 'https://dv').hostname,
          environmentUrl: import.meta.env.VITE_DV_ENV_URL ?? '',
          entityType: 'Table',
          entityName: dvEntity!.name,
          entityLabel: dvEntity!.label,
        },
        fieldMappings: fieldMappings.filter((m) => m.target.name),
        syncConfig: null,
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: mappingKeys.all });
      navigate('/');
    },
  });

  const canProceed = step === 0 ? !!foEntity : step === 1 ? !!dvEntity : !!displayName.trim();

  return (
    <div className={styles.root}>
      {/* Stepper */}
      <div className={styles.stepper}>
        {STEPS.map((label, i) => (
          <div key={label} style={{ display: 'contents' }}>
            <div className={styles.stepItem}>
              <div
                className={`${styles.stepCircle} ${i < step ? styles.stepCircleDone : i === step ? styles.stepCircleActive : styles.stepCircleIdle}`}
              >
                {i < step ? '✓' : i + 1}
              </div>
              <Text weight={i === step ? 'semibold' : 'regular'} style={{ color: i > step ? tokens.colorNeutralForeground3 : undefined }}>
                {label}
              </Text>
            </div>
            {i < STEPS.length - 1 && <div className={styles.stepDivider} />}
          </div>
        ))}
      </div>

      <Divider />

      {/* Step content */}
      <div className={styles.content}>
        {step === 0 && (
          <>
            <Text as="h2" size={500} weight="semibold" className={styles.panelHeader}>
              Select the F&O Data Entity to map from
            </Text>
            <div style={{ height: '500px' }}>
              <EntityBrowser system="FnO" selected={foEntity} onSelect={setFoEntity} />
            </div>
          </>
        )}

        {step === 1 && (
          <>
            <Text as="h2" size={500} weight="semibold" className={styles.panelHeader}>
              Select the Dataverse Table to map to
            </Text>
            <div className={styles.twoPanel}>
              <div>
                <Text size={200} style={{ color: tokens.colorNeutralForeground3 }}>Selected F&O entity</Text>
                <Text weight="semibold" block>{foEntity?.label ?? foEntity?.name}</Text>
              </div>
              <div style={{ height: '500px' }}>
                <EntityBrowser system="Dataverse" selected={dvEntity} onSelect={setDvEntity} />
              </div>
            </div>
          </>
        )}

        {step === 2 && (
          <>
            <div className={styles.nameRow} style={{ marginBottom: tokens.spacingVerticalL }}>
              <Field label="Mapping name" required>
                <Input
                  value={displayName}
                  onChange={(_, d) => setDisplayName(d.value)}
                  placeholder={`${foEntity?.label ?? foEntity?.name} → ${dvEntity?.label ?? dvEntity?.name}`}
                />
              </Field>
              <Field label="Description">
                <Input
                  value={description}
                  onChange={(_, d) => setDescription(d.value)}
                  placeholder="Optional description"
                />
              </Field>
            </div>

            {(!foFields || !dvFields) && <Spinner label="Loading field metadata…" />}

            {foFields && dvFields && (
              <FieldMappingEditor
                sourceFields={foFields}
                targetFields={dvFields}
                mappings={fieldMappings}
                onChange={setFieldMappings}
              />
            )}
          </>
        )}
      </div>

      {/* Navigation */}
      <Divider />
      <div className={styles.actions}>
        <Button
          appearance="subtle"
          icon={<ArrowLeft24Regular />}
          onClick={() => (step === 0 ? navigate('/') : setStep((s) => s - 1))}
        >
          {step === 0 ? 'Cancel' : 'Back'}
        </Button>

        {step < 2 ? (
          <Button
            appearance="primary"
            iconPosition="after"
            icon={<ArrowRight24Regular />}
            disabled={!canProceed}
            onClick={() => setStep((s) => s + 1)}
          >
            Next
          </Button>
        ) : (
          <Button
            appearance="primary"
            icon={<Checkmark24Regular />}
            disabled={!canProceed || createMutation.isPending}
            onClick={() => createMutation.mutate()}
          >
            {createMutation.isPending ? 'Saving…' : 'Save Mapping'}
          </Button>
        )}
      </div>

      {createMutation.isError && (
        <MessageBar intent="error">
          <MessageBarBody>{(createMutation.error as Error).message}</MessageBarBody>
        </MessageBar>
      )}
    </div>
  );
}
