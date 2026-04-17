import { BrowserRouter, Routes, Route, NavLink } from 'react-router-dom';
import {
  FluentProvider,
  webLightTheme,
  makeStyles,
  tokens,
  Text,
} from '@fluentui/react-components';
import { ArrowSwap24Regular } from '@fluentui/react-icons';
import { HomePage } from '@/pages/HomePage';
import { NewMappingPage } from '@/pages/NewMappingPage';
import { EditMappingPage } from '@/pages/EditMappingPage';

const useStyles = makeStyles({
  shell: { minHeight: '100vh', display: 'flex', flexDirection: 'column', background: tokens.colorNeutralBackground2 },
  nav: {
    display: 'flex',
    alignItems: 'center',
    gap: tokens.spacingHorizontalL,
    padding: `0 ${tokens.spacingHorizontalXXL}`,
    height: '48px',
    background: tokens.colorBrandBackground,
    color: '#fff',
  },
  logo: { display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalS, color: '#fff', textDecoration: 'none' },
  main: {
    flex: 1,
    maxWidth: '1400px',
    width: '100%',
    margin: '0 auto',
    padding: tokens.spacingVerticalXL,
    boxSizing: 'border-box',
  },
});

export function App() {
  const styles = useStyles();

  return (
    <FluentProvider theme={webLightTheme}>
      <BrowserRouter>
        <div className={styles.shell}>
          <nav className={styles.nav}>
            <NavLink to="/" className={styles.logo}>
              <ArrowSwap24Regular />
              <Text weight="semibold" size={400} style={{ color: '#fff' }}>
                Dual Write Mapper
              </Text>
            </NavLink>
          </nav>

          <main className={styles.main}>
            <Routes>
              <Route path="/" element={<HomePage />} />
              <Route path="/mappings/new" element={<NewMappingPage />} />
              <Route path="/mappings/:id/edit" element={<EditMappingPage />} />
            </Routes>
          </main>
        </div>
      </BrowserRouter>
    </FluentProvider>
  );
}
