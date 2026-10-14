import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App, type AppPage } from './App';
import { LicenciaBanner } from './components/LicenciaBanner';
import { LicenciaGate } from './components/LicenciaGate';
import './index.css';

const el = document.getElementById('admin-console-root');
if (el) {
  const page = (el.dataset.page ?? 'importacion') as AppPage;
  const userId = el.dataset.userId;
  createRoot(el).render(
    <StrictMode>
      {page !== 'renovar-licencia' && <LicenciaBanner />}
      <LicenciaGate page={page}>
        <App page={page} userId={userId} />
      </LicenciaGate>
    </StrictMode>
  );
}
