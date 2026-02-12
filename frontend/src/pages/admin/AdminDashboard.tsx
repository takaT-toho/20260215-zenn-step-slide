import { useState } from 'react';
import { SlideSetList } from './components/SlideSetList';
import { SessionList } from './components/SessionList';

type TabType = 'slidesets' | 'sessions';

export function AdminDashboard() {
  const [activeTab, setActiveTab] = useState<TabType>('slidesets');

  return (
    <div className="admin-dashboard">
      <div className="admin-tabs">
        <button
          className={`admin-tab ${activeTab === 'slidesets' ? 'active' : ''}`}
          onClick={() => setActiveTab('slidesets')}
        >
          Slide Sets
        </button>
        <button
          className={`admin-tab ${activeTab === 'sessions' ? 'active' : ''}`}
          onClick={() => setActiveTab('sessions')}
        >
          Sessions
        </button>
      </div>

      {activeTab === 'slidesets' && <SlideSetList />}
      {activeTab === 'sessions' && <SessionList />}
    </div>
  );
}
