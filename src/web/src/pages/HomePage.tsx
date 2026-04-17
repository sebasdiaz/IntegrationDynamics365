import { useQuery } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import {
  Button,
  Spinner,
  MessageBar,
  MessageBarBody,
  Text,
  makeStyles,
  tokens,
} from '@fluentui/react-components';
import { Add24Regular } from '@fluentui/react-icons';
import { mappingsApi, mappingKeys } from '@/api/mappings';
import { MappingList } from '@/components/MappingList/MappingList';

const useStyles = makeStyles({
  root: { display: 'flex', flexDirection: 'column', gap: tokens.spacingVerticalL },
  header: { display: 'flex', justifyContent: 'space-between', alignItems: 'center' },
  empty: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    gap: tokens.spacingVerticalM,
    padding: `${tokens.spacingVerticalXXL} 0`,
    color: tokens.colorNeutralForeground3,
  },
});

export function HomePage() {
  const styles = useStyles();
  const navigate = useNavigate();

  const { data, isLoading, error } = useQuery({
    queryKey: mappingKeys.list(),
    queryFn: () => mappingsApi.list(),
  });

  return (
    <div className={styles.root}>
      <div className={styles.header}>
        <div>
          <Text as="h1" size={700} weight="semibold">Field Mappings</Text>
          <Text style={{ color: tokens.colorNeutralForeground3 }}>
            Define how fields sync between D365 F&O and Dataverse
          </Text>
        </div>
        <Button
          appearance="primary"
          icon={<Add24Regular />}
          onClick={() => navigate('/mappings/new')}
        >
          New Mapping
        </Button>
      </div>

      {isLoading && <Spinner label="Loading mappings…" />}

      {error && (
        <MessageBar intent="error">
          <MessageBarBody>{(error as Error).message}</MessageBarBody>
        </MessageBar>
      )}

      {!isLoading && !error && data && data.length === 0 && (
        <div className={styles.empty}>
          <Text size={500}>No mappings yet</Text>
          <Text>Create your first field mapping to get started.</Text>
          <Button appearance="primary" icon={<Add24Regular />} onClick={() => navigate('/mappings/new')}>
            New Mapping
          </Button>
        </div>
      )}

      {data && data.length > 0 && <MappingList mappings={data} />}
    </div>
  );
}
