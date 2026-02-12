import { Routes, Route } from 'react-router-dom';
import './App.css';
import { SessionCreate } from './pages/SessionCreate';
import { PresenterView } from './pages/PresenterView';
import { AudienceView } from './pages/AudienceView';
import { AdminLayout } from './pages/admin/AdminLayout';
import { AdminDashboard } from './pages/admin/AdminDashboard';
import { SlideSetCreate } from './pages/admin/SlideSetCreate';
import { SlideSetDetail } from './pages/admin/SlideSetDetail';
import { SessionCreate as AdminSessionCreate } from './pages/admin/SessionCreate';
import { SessionDetail } from './pages/admin/SessionDetail';
import { SessionAnalytics } from './pages/admin/SessionAnalytics';

function App() {
  return (
    <Routes>
      <Route path="/" element={<SessionCreate />} />
      <Route path="/presenter" element={<PresenterView />} />
      <Route path="/audience" element={<AudienceView />} />

      {/* Admin routes */}
      <Route path="/admin" element={<AdminLayout />}>
        <Route index element={<AdminDashboard />} />
        <Route path="slidesets/new" element={<SlideSetCreate />} />
        <Route path="slidesets/:id" element={<SlideSetDetail />} />
        <Route path="sessions/new" element={<AdminSessionCreate />} />
        <Route path="sessions/:id" element={<SessionDetail />} />
        <Route path="sessions/:id/analytics" element={<SessionAnalytics />} />
      </Route>
    </Routes>
  );
}

export default App;
