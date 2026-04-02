# GASTRO-SPOT: GLOBAL UI/UX AUDIT & MIGRATION PLAN
**Generated:** 2026-01-17  
**Role:** Senior Blazor + MAUI UI/UX Architect  
**Target Architecture:** Microsoft MAUI Blazor Web App (ASP.NET Core 10.0)  
**Status:** 🔴 PLANNING PHASE - NO CODE MODIFICATIONS YET

---

## EXECUTIVE SUMMARY

### Current State
- **Project Stage:** Documentation only - no source code detected
- **Target Pattern:** Hybrid Blazor architecture (Web + MAUI)
- **Design System:** Radzen FREE components (Material3 Dark theme)
- **Scope:** Full UI/UX standardization before implementation

### Critical Finding
⚠️ **SOURCE CODE NOT FOUND** - This audit plan is prepared BEFORE implementation.  
This is **OPTIMAL** - we establish UI/UX standards BEFORE writing any code (shift-left approach).

---

## 1. ARCHITECTURE OVERVIEW

### Target Solution Structure (Microsoft Tutorial Pattern)
```
GastroSpot.sln
│
├── GastroSpot.Web/                    # Blazor Web App (SSR + InteractiveServer)
│   ├── Components/
│   │   ├── Layout/
│   │   │   ├── MainLayout.razor       # Web App Shell
│   │   │   ├── NavMenu.razor          # Sidebar navigation
│   │   │   └── TopBar.razor           # Top navigation bar
│   │   ├── Pages/                     # Routable pages (@page)
│   │   └── UI/                        # Reusable UI components
│   ├── wwwroot/
│   │   ├── css/
│   │   │   ├── tokens.css             # Design tokens (colors, spacing, typography)
│   │   │   ├── theme-dark.css         # Material3 Dark theme
│   │   │   └── app.css                # Global app styles
│   │   └── js/
│   └── Program.cs
│
├── GastroSpot.MauiApp/                # .NET MAUI Blazor App
│   ├── Components/
│   │   ├── Layout/
│   │   │   ├── MobileLayout.razor     # Mobile App Shell
│   │   │   ├── TopAppBar.razor        # Mobile top bar
│   │   │   └── BottomNav.razor        # Mobile bottom navigation
│   │   └── Pages/                     # Mobile-specific pages
│   ├── Resources/
│   │   └── Styles/
│   │       ├── Colors.xaml            # MAUI color resources
│   │       └── Styles.xaml            # MAUI styles
│   ├── Platforms/
│   │   ├── Android/
│   │   ├── iOS/
│   │   └── Windows/
│   ├── MauiProgram.cs
│   └── MainPage.xaml
│
├── GastroSpot.Shared/                 # Shared components & logic
│   ├── Components/
│   │   ├── Base/                      # Base components (wrapping Radzen)
│   │   │   ├── GSButton.razor
│   │   │   ├── GSTextField.razor
│   │   │   ├── GSCard.razor
│   │   │   └── GSDataGrid.razor
│   │   ├── Forms/                     # Form patterns
│   │   └── Lists/                     # List patterns
│   ├── Models/
│   ├── Services/
│   └── ViewModels/
│
└── GastroSpot.Api/                    # ASP.NET Core Web API
    └── Controllers/
```

---

## 2. GLOBAL UI/UX RULES

### A. Design System Foundation
```css
/* MANDATORY: No inline styles, no page-level CSS */

/* ✅ CORRECT: Use design tokens */
.gs-primary-action {
    background: var(--gs-color-primary);
    padding: var(--gs-spacing-md);
}

/* ❌ WRONG: Inline or page-specific */
<button style="background: #1976d2; padding: 12px;">
```

### B. Component Hierarchy
```
┌─────────────────────────────────────┐
│ ONLY USE THESE                      │
├─────────────────────────────────────┤
│ 1. Radzen Components (FREE)         │
│ 2. Base Components (GS prefix)      │
│ 3. Pattern Components (Forms/Lists) │
└─────────────────────────────────────┘

🚫 FORBIDDEN:
- Raw <input>, <button>, <select>, <textarea>
- Inline styles (style="...")
- Page-level CSS (*.razor.css) without architectural justification
- Third-party paid components
```

### C. Theme Configuration
```csharp
// Radzen Material3 Dark (FREE)
builder.Services.AddRadzenComponents();

// Global theme switches (root level)
data-theme="dark"              // dark only
data-font="md"                 // sm | md | lg
data-density="comfortable"     // compact | comfortable
data-look="material"           // material only
```

### D. One Primary Action Rule
**Every screen has EXACTLY ONE primary action**

| Screen Type | Primary Action | Secondary Actions |
|-------------|---------------|-------------------|
| List | "Add New" | Search, Filter, Export |
| Form (Create) | "Save" | Cancel |
| Form (Edit) | "Update" | Cancel, Delete |
| Details | "Edit" | Back, Delete, Share |
| Dashboard | "View Report" | Refresh, Settings |

---

## 3. LAYOUT SPECIFICATIONS

### 3.1 WEB LAYOUT (Desktop/Tablet)

#### App Shell Structure
```razor
<!-- MainLayout.razor -->
<div class="gs-app-shell">
    <!-- Topbar: 64px height, sticky -->
    <header class="gs-topbar">
        <div class="gs-logo">GASTRO-SPOT</div>
        <div class="gs-topbar-actions">
            <RadzenButton Icon="notifications" />
            <RadzenProfileMenu />
        </div>
    </header>
    
    <!-- Sidebar: 280px width, collapsible to 72px -->
    <aside class="gs-sidebar">
        <NavMenu />
    </aside>
    
    <!-- Main Content: max-width 1400px, centered -->
    <main class="gs-main">
        <!-- Page Header: Title + Primary CTA -->
        <div class="gs-page-header">
            <h1>@PageTitle</h1>
            <RadzenButton Text="@PrimaryAction" ButtonStyle="Primary" />
        </div>
        
        <!-- Content Area -->
        <div class="gs-content">
            @Body
        </div>
    </main>
</div>
```

#### Grid System (Radzen-compatible)
- **Form Fields:** 6/6 columns (2 fields per row max)
- **Long Fields:** 12/12 columns (full width)
- **Content Max-Width:** 1400px
- **Gutters:** 24px (var(--gs-spacing-lg))

#### Responsive Breakpoints
```css
/* Desktop First approach */
--breakpoint-xl: 1920px;
--breakpoint-lg: 1400px;
--breakpoint-md: 1024px;
--breakpoint-sm: 768px;   /* Switch to mobile layout */
--breakpoint-xs: 480px;
```

### 3.2 MOBILE LAYOUT (Phone/Small Tablet)

#### App Shell Structure
```razor
<!-- MobileLayout.razor -->
<div class="gs-mobile-shell">
    <!-- Top App Bar: 56px height -->
    <header class="gs-mobile-topbar">
        <RadzenButton Icon="arrow_back" ButtonStyle="Text" />
        <h1>@PageTitle</h1>
        <div class="gs-mobile-actions">
            <!-- Max 1-2 critical actions -->
            <RadzenButton Icon="more_vert" />
        </div>
    </header>
    
    <!-- Scrollable Content -->
    <main class="gs-mobile-content">
        @Body
    </main>
    
    <!-- Bottom Navigation: 5 tabs max -->
    <nav class="gs-bottom-nav">
        <RadzenButton Icon="home" Text="Home" />
        <RadzenButton Icon="search" Text="Search" />
        <RadzenButton Icon="favorite" Text="Favorites" />
        <RadzenButton Icon="notifications" Text="Alerts" />
        <RadzenButton Icon="person" Text="Profile" />
    </nav>
</div>
```

#### Mobile-Specific Rules
- **Single Column Forms:** 12/12 grid always
- **Sticky CTA:** Bottom-fixed for long forms
- **Keyboard Safety:** 56px bottom padding when input focused
- **Swipe Actions:** Left swipe = Delete, Right swipe = Archive
- **Bottom Sheet:** For filters and secondary actions
- **No Hover States:** Use active/pressed states

---

## 4. PATTERN LIBRARY

### 4.1 FORMS

#### Short Form (1-7 fields)
```razor
<!-- Web: 6/6 grid, inline validation -->
<EditForm Model="@model">
    <DataAnnotationsValidator />
    
    <RadzenRow>
        <RadzenColumn Size="6">
            <GSTextField Label="Restaurant Name" @bind-Value="model.Name" Required />
        </RadzenColumn>
        <RadzenColumn Size="6">
            <GSTextField Label="City" @bind-Value="model.City" Required />
        </RadzenColumn>
    </RadzenRow>
    
    <!-- CTA: Right-aligned -->
    <div class="gs-form-actions">
        <RadzenButton Text="Cancel" ButtonStyle="Light" />
        <RadzenButton Text="Save" ButtonType="Submit" ButtonStyle="Primary" />
    </div>
</EditForm>

<!-- Mobile: 12/12 grid, sticky CTA -->
<EditForm Model="@model">
    <div class="gs-mobile-form">
        <GSTextField Label="Restaurant Name" @bind-Value="model.Name" />
        <GSTextField Label="City" @bind-Value="model.City" />
    </div>
    
    <div class="gs-mobile-sticky-actions">
        <RadzenButton Text="Save" ButtonType="Submit" Variant="Filled" />
    </div>
</EditForm>
```

#### Long Form (8+ fields)
```razor
<!-- Web: Sectioned with RadzenCard -->
<RadzenCard>
    <h3>Basic Information</h3>
    <!-- Max 5-7 fields per section -->
</RadzenCard>

<RadzenCard>
    <h3>Contact Details</h3>
    <!-- Next section -->
</RadzenCard>

<!-- Mobile: Stepper or Accordion -->
<RadzenSteps>
    <Steps>
        <RadzenStepsItem Text="Basic Info" />
        <RadzenStepsItem Text="Contact" />
        <RadzenStepsItem Text="Review" />
    </Steps>
</RadzenSteps>
```

#### Validation Pattern
```razor
<!-- Inline errors below field -->
<GSTextField Label="Email" @bind-Value="model.Email" />
<ValidationMessage For="@(() => model.Email)" />

<!-- Error summary at top (optional for long forms) -->
<RadzenAlert AlertStyle="Danger" Visible="@HasErrors">
    <ValidationSummary />
</RadzenAlert>
```

### 4.2 LISTS

#### Web List (Table with Toolbar)
```razor
<div class="gs-list-container">
    <!-- Toolbar -->
    <div class="gs-list-toolbar">
        <RadzenTextBox Placeholder="Search..." Icon="search" />
        <RadzenButton Icon="filter_list" Text="Filters" />
        <RadzenButton Icon="sort" Text="Sort" />
        <RadzenButton Icon="add" Text="Add New" ButtonStyle="Primary" />
    </div>
    
    <!-- DataGrid -->
    <RadzenDataGrid Data="@items" TItem="Restaurant">
        <Columns>
            <RadzenDataGridColumn Property="Name" Title="Name" />
            <RadzenDataGridColumn Property="City" Title="City" />
            <RadzenDataGridColumn Property="Status">
                <Template>
                    <RadzenBadge Text="@context.Status" />
                </Template>
            </RadzenDataGridColumn>
            <RadzenDataGridColumn Title="Actions" Width="120px">
                <Template>
                    <RadzenButton Icon="edit" Size="Small" />
                    <RadzenButton Icon="delete" Size="Small" />
                </Template>
            </RadzenDataGridColumn>
        </Columns>
    </RadzenDataGrid>
    
    <!-- Pagination -->
    <RadzenPager />
</div>
```

#### Mobile List (Cards with Swipe)
```razor
<div class="gs-mobile-list">
    @foreach (var item in items)
    {
        <RadzenCard class="gs-list-card" @onclick="() => Navigate(item.Id)">
            <div class="gs-card-header">
                <h3>@item.Name</h3>
                <RadzenBadge Text="@item.Status" />
            </div>
            <p>@item.City</p>
            
            <!-- Swipe actions -->
            <div class="gs-swipe-actions">
                <RadzenButton Icon="edit" />
                <RadzenButton Icon="delete" ButtonStyle="Danger" />
            </div>
        </RadzenCard>
    }
</div>

<!-- Filters: Bottom Sheet -->
<RadzenDialog>
    <!-- Filter controls -->
</RadzenDialog>
```

### 4.3 DETAILS / REPORTS

#### Read-Only Details
```razor
<!-- Web: 2-column layout -->
<RadzenCard>
    <RadzenRow>
        <RadzenColumn Size="6">
            <dt>Restaurant Name</dt>
            <dd>@model.Name</dd>
        </RadzenColumn>
        <RadzenColumn Size="6">
            <dt>Status</dt>
            <dd><RadzenBadge Text="@model.Status" /></dd>
        </RadzenColumn>
    </RadzenRow>
</RadzenCard>

<!-- Export Actions -->
<div class="gs-export-actions">
    <RadzenButton Icon="print" Text="Print" />
    <RadzenButton Icon="file_download" Text="Export PDF" />
</div>
```

---

## 5. UI STATES MANAGEMENT

### Required States for Every Screen
```razor
@if (isLoading)
{
    <div class="gs-state-loading">
        <RadzenProgressBarCircular />
        <p>Loading...</p>
    </div>
}
else if (hasError)
{
    <div class="gs-state-error">
        <RadzenAlert AlertStyle="Danger">
            <strong>Error:</strong> @errorMessage
        </RadzenAlert>
        <RadzenButton Text="Retry" Icon="refresh" />
    </div>
}
else if (isEmpty)
{
    <div class="gs-state-empty">
        <RadzenIcon Icon="inbox" Size="64px" />
        <h3>No items found</h3>
        <RadzenButton Text="Add First Item" ButtonStyle="Primary" />
    </div>
}
else
{
    <!-- SUCCESS: Display content -->
    @Body
}
```

### Dirty State (Forms)
```razor
@inject NavigationManager Navigation

@code {
    private bool isDirty = false;
    
    protected override void OnInitialized()
    {
        Navigation.RegisterLocationChangingHandler(OnLocationChanging);
    }
    
    private ValueTask OnLocationChanging(LocationChangingContext context)
    {
        if (isDirty)
        {
            // Show confirmation dialog
            context.PreventNavigation();
            ShowConfirmDialog();
        }
        return ValueTask.CompletedTask;
    }
}
```

---

## 6. NAVIGATION PATTERNS

### Web Navigation
```razor
<!-- Sidebar Menu (MainLayout) -->
<RadzenPanelMenu>
    <RadzenPanelMenuItem Text="Dashboard" Icon="dashboard" Path="/" />
    <RadzenPanelMenuItem Text="Restaurants" Icon="restaurant" Path="/restaurants" />
    <RadzenPanelMenuItem Text="Menus" Icon="menu_book" Path="/menus" />
    <RadzenPanelMenuItem Text="Orders" Icon="receipt" Path="/orders" />
    <RadzenPanelMenuItem Text="Reports" Icon="assessment" Path="/reports" />
    <RadzenPanelMenuItem Text="Settings" Icon="settings" Path="/settings" />
</RadzenPanelMenu>

<!-- Breadcrumbs (Page Header) -->
<RadzenBreadCrumb>
    <RadzenBreadCrumbItem Text="Home" Path="/" />
    <RadzenBreadCrumbItem Text="Restaurants" Path="/restaurants" />
    <RadzenBreadCrumbItem Text="Edit" />
</RadzenBreadCrumb>
```

### Mobile Navigation
```razor
<!-- Bottom Navigation (5 items max) -->
<div class="gs-bottom-nav">
    <NavLink href="/" Match="NavLinkMatch.All">
        <RadzenIcon Icon="home" />
        <span>Home</span>
    </NavLink>
    <NavLink href="/search">
        <RadzenIcon Icon="search" />
        <span>Search</span>
    </NavLink>
    <NavLink href="/favorites">
        <RadzenIcon Icon="favorite" />
        <span>Favorites</span>
    </NavLink>
    <NavLink href="/orders">
        <RadzenIcon Icon="receipt" />
        <span>Orders</span>
    </NavLink>
    <NavLink href="/profile">
        <RadzenIcon Icon="person" />
        <span>Profile</span>
    </NavLink>
</div>

<!-- Top App Bar: Back + Title + Actions -->
<div class="gs-mobile-topbar">
    <RadzenButton Icon="arrow_back" @onclick="GoBack" />
    <h1>@PageTitle</h1>
    <RadzenButton Icon="more_vert" @onclick="ShowMenu" />
</div>
```

---

## 7. ACTION HIERARCHY

### Visual Hierarchy
```razor
<!-- PRIMARY: Filled, colored -->
<RadzenButton Text="Save" ButtonStyle="Primary" Variant="Filled" />

<!-- SECONDARY: Outlined, neutral -->
<RadzenButton Text="Cancel" ButtonStyle="Light" Variant="Outlined" />

<!-- DESTRUCTIVE: Red, requires confirmation -->
<RadzenButton Text="Delete" ButtonStyle="Danger" 
              @onclick="() => ConfirmDelete()" />

<!-- TERTIARY: Text only, low emphasis -->
<RadzenButton Text="Learn More" ButtonStyle="Text" />
```

### Action Placement
| Context | Primary Location | Secondary Location |
|---------|-----------------|-------------------|
| Forms (Web) | Bottom-right | Bottom-left |
| Forms (Mobile) | Sticky bottom (full width) | Top toolbar |
| Lists (Web) | Top-right toolbar | Row actions (icons) |
| Lists (Mobile) | Floating Action Button | Swipe actions |
| Details (Web) | Top-right | Bottom of card |
| Details (Mobile) | Top toolbar | Bottom sheet menu |

---

## 8. ACCESSIBILITY & PERFORMANCE

### Accessibility Requirements
- **Keyboard Navigation:** All interactive elements accessible via Tab
- **ARIA Labels:** Proper labels for icons-only buttons
- **Color Contrast:** WCAG AA (4.5:1 for text, 3:1 for UI)
- **Focus Indicators:** Visible focus ring (2px, primary color)
- **Screen Reader:** Semantic HTML + ARIA roles

### Performance Targets
- **First Contentful Paint:** < 1.5s
- **Time to Interactive:** < 3.5s
- **Lighthouse Score:** > 90
- **Bundle Size:** < 500KB (initial load)

---

## 9. FILE-LEVEL REFACTOR PLAN

### Phase 1: Foundation (Week 1)
**Prerequisites before any UI development**

#### 1.1 Design System Setup
```
📁 GastroSpot.Web/wwwroot/css/
├── tokens.css               ✅ CREATE
│   ├── Color tokens (Material3 Dark)
│   ├── Typography scale (sm, md, lg)
│   ├── Spacing scale (4px grid)
│   └── Elevation/shadows
├── theme-dark.css           ✅ CREATE
│   └── Radzen Material3 Dark overrides
└── app.css                  ✅ CREATE
    └── Global app styles (minimal)
```

**tokens.css Template:**
```css
:root {
    /* Colors - Material3 Dark */
    --gs-color-primary: #BB86FC;
    --gs-color-primary-variant: #3700B3;
    --gs-color-secondary: #03DAC6;
    --gs-color-error: #CF6679;
    --gs-color-background: #121212;
    --gs-color-surface: #1E1E1E;
    --gs-color-on-primary: #000000;
    --gs-color-on-background: #FFFFFF;
    
    /* Typography */
    --gs-font-family: 'Roboto', sans-serif;
    --gs-font-size-sm: 12px;
    --gs-font-size-md: 14px;
    --gs-font-size-lg: 16px;
    --gs-font-size-xl: 20px;
    --gs-font-size-2xl: 24px;
    
    /* Spacing (4px grid) */
    --gs-spacing-xs: 4px;
    --gs-spacing-sm: 8px;
    --gs-spacing-md: 16px;
    --gs-spacing-lg: 24px;
    --gs-spacing-xl: 32px;
    --gs-spacing-2xl: 48px;
    
    /* Layout */
    --gs-topbar-height: 64px;
    --gs-sidebar-width: 280px;
    --gs-sidebar-collapsed: 72px;
    --gs-mobile-topbar: 56px;
    --gs-mobile-bottomnav: 56px;
    --gs-content-max-width: 1400px;
    
    /* Radzen overrides */
    --rz-primary: var(--gs-color-primary);
    --rz-secondary: var(--gs-color-secondary);
}
```

#### 1.2 Base Components Library
```
📁 GastroSpot.Shared/Components/Base/
├── GSButton.razor           ✅ CREATE
├── GSTextField.razor        ✅ CREATE
├── GSTextArea.razor         ✅ CREATE
├── GSDropdown.razor         ✅ CREATE
├── GSCheckbox.razor         ✅ CREATE
├── GSRadio.razor            ✅ CREATE
├── GSDatePicker.razor       ✅ CREATE
├── GSCard.razor             ✅ CREATE
├── GSDataGrid.razor         ✅ CREATE
├── GSBadge.razor            ✅ CREATE
└── GSAlert.razor            ✅ CREATE
```

**Example: GSButton.razor**
```razor
@inherits ComponentBase

<RadzenButton 
    Text="@Text"
    Icon="@Icon"
    ButtonStyle="@ButtonStyle"
    Variant="@Variant"
    Size="@Size"
    Disabled="@Disabled"
    Click="@OnClick"
    class="gs-button @CssClass" />

@code {
    [Parameter] public string? Text { get; set; }
    [Parameter] public string? Icon { get; set; }
    [Parameter] public ButtonStyle ButtonStyle { get; set; } = ButtonStyle.Primary;
    [Parameter] public Variant Variant { get; set; } = Variant.Filled;
    [Parameter] public ButtonSize Size { get; set; } = ButtonSize.Medium;
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }
    [Parameter] public string? CssClass { get; set; }
}
```

### Phase 2: App Shell (Week 1-2)

#### 2.1 Web App Shell
```
📁 GastroSpot.Web/Components/Layout/
├── MainLayout.razor         ✅ CREATE
├── TopBar.razor             ✅ CREATE
├── NavMenu.razor            ✅ CREATE
└── PageHeader.razor         ✅ CREATE
```

**MainLayout.razor Structure:**
```razor
@inherits LayoutComponentBase

<div class="gs-app-shell" data-theme="dark" data-font="md" data-density="comfortable">
    <TopBar />
    <NavMenu />
    
    <main class="gs-main">
        <PageHeader Title="@PageTitle" PrimaryAction="@PrimaryAction" />
        
        <div class="gs-content">
            @Body
        </div>
    </main>
</div>

@code {
    [Parameter] public string PageTitle { get; set; } = "GASTRO-SPOT";
    [Parameter] public RenderFragment? PrimaryAction { get; set; }
}
```

#### 2.2 Mobile App Shell
```
📁 GastroSpot.MauiApp/Components/Layout/
├── MobileLayout.razor       ✅ CREATE
├── TopAppBar.razor          ✅ CREATE
└── BottomNav.razor          ✅ CREATE
```

### Phase 3: Page Templates (Week 2-3)

#### 3.1 Create Page Templates
```
📁 GastroSpot.Shared/Components/Templates/
├── ListPageTemplate.razor       ✅ CREATE
├── FormPageTemplate.razor       ✅ CREATE
├── DetailsPageTemplate.razor    ✅ CREATE
└── DashboardTemplate.razor      ✅ CREATE
```

**ListPageTemplate.razor:**
```razor
<div class="gs-list-page">
    <div class="gs-list-toolbar">
        <RadzenTextBox Placeholder="Search..." Icon="search" @bind-Value="SearchTerm" />
        <RadzenButton Icon="filter_list" Text="Filters" Click="@ShowFilters" />
        <RadzenButton Icon="add" Text="@AddNewText" ButtonStyle="Primary" Click="@OnAddNew" />
    </div>
    
    @if (IsLoading)
    {
        <GSLoadingState Message="@LoadingMessage" />
    }
    else if (Items == null || !Items.Any())
    {
        <GSEmptyState Title="@EmptyTitle" Message="@EmptyMessage" ActionText="@AddNewText" OnAction="@OnAddNew" />
    }
    else
    {
        <RadzenDataGrid Data="@Items" TItem="TItem">
            @ChildContent
        </RadzenDataGrid>
    }
</div>

@code {
    [Parameter] public string AddNewText { get; set; } = "Add New";
    [Parameter] public string EmptyTitle { get; set; } = "No items found";
    [Parameter] public string EmptyMessage { get; set; }
    [Parameter] public IEnumerable<TItem>? Items { get; set; }
    [Parameter] public bool IsLoading { get; set; }
    [Parameter] public EventCallback OnAddNew { get; set; }
    [Parameter] public RenderFragment ChildContent { get; set; }
    [Parameter] public string SearchTerm { get; set; }
    
    [Parameter] public Type TItem { get; set; }
}
```

### Phase 4: Domain Pages (Week 3-5)

Based on GASTRO-SPOT documentation, create pages for:

#### 4.1 Restaurant Management
```
📁 GastroSpot.Web/Components/Pages/Restaurants/
├── RestaurantList.razor         ✅ CREATE (uses ListPageTemplate)
├── RestaurantForm.razor         ✅ CREATE (uses FormPageTemplate)
├── RestaurantDetails.razor      ✅ CREATE (uses DetailsPageTemplate)
└── _Imports.razor               ✅ CREATE
```

#### 4.2 Menu Management
```
📁 GastroSpot.Web/Components/Pages/Menus/
├── MenuList.razor               ✅ CREATE
├── MenuForm.razor               ✅ CREATE
├── MenuItemForm.razor           ✅ CREATE
└── MenuPreview.razor            ✅ CREATE
```

#### 4.3 Order Management
```
📁 GastroSpot.Web/Components/Pages/Orders/
├── OrderList.razor              ✅ CREATE
├── OrderDetails.razor           ✅ CREATE
└── OrderTracking.razor          ✅ CREATE
```

#### 4.4 Reports & Analytics
```
📁 GastroSpot.Web/Components/Pages/Reports/
├── Dashboard.razor              ✅ CREATE
├── SalesReport.razor            ✅ CREATE
└── InventoryReport.razor        ✅ CREATE
```

### Phase 5: Mobile Adaptations (Week 5-6)

#### 5.1 Mobile-Specific Pages
```
📁 GastroSpot.MauiApp/Components/Pages/
├── RestaurantListMobile.razor   ✅ CREATE (card-based)
├── MenuMobile.razor             ✅ CREATE (bottom sheet filters)
├── OrderMobile.razor            ✅ CREATE (swipe actions)
└── ProfileMobile.razor          ✅ CREATE
```

---

## 10. EXECUTION STEPS (ORDERED)

### ✅ Step 1: Project Initialization (Day 1)
```powershell
# Create solution structure following Microsoft tutorial
dotnet new sln -n GastroSpot
dotnet new blazor -n GastroSpot.Web -o GastroSpot.Web
dotnet new maui-blazor -n GastroSpot.MauiApp -o GastroSpot.MauiApp
dotnet new classlib -n GastroSpot.Shared -o GastroSpot.Shared
dotnet sln add GastroSpot.Web GastroSpot.MauiApp GastroSpot.Shared

# Install Radzen FREE
cd GastroSpot.Web
dotnet add package Radzen.Blazor
cd ../GastroSpot.MauiApp
dotnet add package Radzen.Blazor
cd ../GastroSpot.Shared
dotnet add package Radzen.Blazor
```

### ✅ Step 2: Design System Foundation (Day 1-2)
```
1. Create tokens.css (color, typography, spacing)
2. Create theme-dark.css (Material3 Dark)
3. Create app.css (global styles)
4. Configure Radzen in Program.cs
5. Test theme switches (data-font, data-density)
```

**Validation:**
```powershell
# Visual check: Dark theme applied
# Visual check: Font scale works (sm/md/lg)
# Visual check: Density switch works
```

### ✅ Step 3: Base Components (Day 3-5)
```
1. Create GSButton.razor (wraps RadzenButton)
2. Create GSTextField.razor (wraps RadzenTextBox)
3. Create GSCard.razor (wraps RadzenCard)
4. Create GSDataGrid.razor (wraps RadzenDataGrid)
5. Create GSAlert.razor (wraps RadzenAlert)
6. Test all base components in Storybook/demo page
```

**Validation:**
```razor
<!-- Create: Components/Pages/ComponentShowcase.razor -->
@page "/showcase"

<h1>Component Showcase</h1>

<GSButton Text="Primary" ButtonStyle="Primary" />
<GSButton Text="Secondary" ButtonStyle="Light" />
<GSButton Text="Danger" ButtonStyle="Danger" />

<GSTextField Label="Email" Placeholder="Enter email" />
<GSCard>
    <h3>Card Title</h3>
    <p>Card content</p>
</GSCard>
```

### ✅ Step 4: Web App Shell (Day 6-7)
```
1. Create MainLayout.razor
2. Create TopBar.razor (logo + profile menu)
3. Create NavMenu.razor (sidebar with RadzenPanelMenu)
4. Create PageHeader.razor (title + breadcrumb + primary CTA)
5. Wire up navigation
```

**Validation:**
```powershell
# Run Web app
cd GastroSpot.Web
dotnet run

# Check:
# - Topbar visible, 64px height
# - Sidebar visible, 280px width, collapsible
# - Page header shows title + CTA
# - Navigation works
```

### ✅ Step 5: Mobile App Shell (Day 8-9)
```
1. Create MobileLayout.razor
2. Create TopAppBar.razor (back + title + actions)
3. Create BottomNav.razor (5 tabs max)
4. Configure MAUI routing
5. Test on Android emulator
```

**Validation:**
```powershell
# Run MAUI app
cd GastroSpot.MauiApp
dotnet build -t:Run -f net10.0-android

# Check:
# - Top app bar visible, 56px height
# - Bottom navigation visible, 5 items
# - Navigation switches pages
# - Back button works
```

### ✅ Step 6: Page Templates (Day 10-12)
```
1. Create ListPageTemplate.razor (with states)
2. Create FormPageTemplate.razor (with validation)
3. Create DetailsPageTemplate.razor (read-only)
4. Create DashboardTemplate.razor (widgets)
5. Test templates with mock data
```

**Validation:**
```razor
<!-- Test: Pages/TestList.razor -->
@page "/test-list"

<ListPageTemplate TItem="Restaurant" 
                 Items="@restaurants"
                 IsLoading="@isLoading"
                 AddNewText="Add Restaurant"
                 OnAddNew="@(() => NavigateTo("/restaurants/new"))">
    <Columns>
        <RadzenDataGridColumn Property="Name" Title="Name" />
        <RadzenDataGridColumn Property="City" Title="City" />
    </Columns>
</ListPageTemplate>
```

### ✅ Step 7: Domain Pages - Restaurants (Day 13-15)
```
1. Create RestaurantList.razor (Web)
2. Create RestaurantForm.razor (Web)
3. Create RestaurantDetails.razor (Web)
4. Create RestaurantListMobile.razor (MAUI)
5. Wire up services (mock data initially)
```

**Validation:**
```powershell
# Web: Navigate to /restaurants
# - See list with search, filters, "Add New"
# - Click "Add New" → form appears
# - Fill form → save → see in list
# - Click row → details page

# Mobile: Navigate to /restaurants
# - See cards layout
# - Pull to refresh works
# - Swipe actions work
# - Bottom sheet filters work
```

### ✅ Step 8: Domain Pages - Menus (Day 16-18)
```
1. Create MenuList.razor
2. Create MenuForm.razor (with sections)
3. Create MenuItemForm.razor (nested)
4. Create MenuPreview.razor (read-only)
```

### ✅ Step 9: Domain Pages - Orders (Day 19-21)
```
1. Create OrderList.razor
2. Create OrderDetails.razor
3. Create OrderTracking.razor (real-time updates)
```

### ✅ Step 10: Domain Pages - Reports (Day 22-24)
```
1. Create Dashboard.razor (widgets + charts)
2. Create SalesReport.razor (table + export)
3. Create InventoryReport.razor (alerts)
```

### ✅ Step 11: Mobile Adaptations (Day 25-27)
```
1. Test all pages on mobile emulator
2. Add mobile-specific interactions (swipe, bottom sheets)
3. Fix keyboard issues (sticky CTA)
4. Add pull-to-refresh
```

### ✅ Step 12: Polish & Accessibility (Day 28-30)
```
1. Keyboard navigation audit
2. ARIA labels for icon buttons
3. Focus indicators
4. Color contrast check (WCAG AA)
5. Screen reader test
```

---

## 11. QUALITY GATES

### Gate 1: Design System (After Step 3)
```powershell
# Build check
dotnet build

# Manual checks:
# ✅ tokens.css loaded
# ✅ Dark theme applied
# ✅ Font scale works (sm/md/lg)
# ✅ All base components render
# ✅ No console errors
```

**Exit Criteria:**
- [ ] All base components work
- [ ] Theme switches work
- [ ] No inline styles in components
- [ ] Build succeeds

### Gate 2: App Shell (After Step 5)
```powershell
# Run Web
cd GastroSpot.Web && dotnet run
# Check: Topbar + Sidebar + Page Header

# Run MAUI
cd GastroSpot.MauiApp && dotnet build -t:Run -f net10.0-android
# Check: Top App Bar + Bottom Nav
```

**Exit Criteria:**
- [ ] Web layout matches specification
- [ ] Mobile layout matches specification
- [ ] Navigation works in both
- [ ] No layout shift on load

### Gate 3: Templates (After Step 6)
**Exit Criteria:**
- [ ] All 4 templates work with mock data
- [ ] Loading state shows spinner
- [ ] Empty state shows message + CTA
- [ ] Error state shows retry button
- [ ] Success state shows content

### Gate 4: Domain Pages (After Step 10)
**Exit Criteria:**
- [ ] All domain pages functional
- [ ] Forms validate correctly
- [ ] Lists filter/sort/paginate
- [ ] Details pages show data
- [ ] Primary actions work

### Gate 5: Mobile (After Step 11)
**Exit Criteria:**
- [ ] All pages work on Android emulator
- [ ] Swipe actions work
- [ ] Bottom sheets work
- [ ] Keyboard doesn't cover inputs
- [ ] Pull-to-refresh works

### Gate 6: Final Audit (After Step 12)
```powershell
# Automated checks
dotnet build
dotnet test

# Lighthouse audit (Web)
# Target: Performance > 90, Accessibility > 90

# Manual checks
# ✅ No inline styles anywhere
# ✅ No raw input/button/select
# ✅ No page-level CSS
# ✅ All pages have loading/empty/error states
# ✅ Forms validate
# ✅ Keyboard navigation works
# ✅ Screen reader announces properly
```

**Exit Criteria:**
- [ ] Build succeeds
- [ ] Tests pass
- [ ] Lighthouse > 90
- [ ] No P0 violations
- [ ] All DoD items checked

---

## 12. UX CONSISTENCY CHECKLIST

### A. Layout Consistency
- [ ] All Web pages use MainLayout
- [ ] All Mobile pages use MobileLayout
- [ ] Page headers present on all pages
- [ ] Primary action visible on all pages
- [ ] Content max-width enforced (1400px Web)

### B. Component Consistency
- [ ] Only Base Components used (GS* prefix)
- [ ] No raw input/button/select/textarea
- [ ] No inline styles anywhere
- [ ] No page-level CSS (except justified)
- [ ] Radzen components configured uniformly

### C. Navigation Consistency
- [ ] Web: Sidebar always shows active page
- [ ] Mobile: Bottom nav always shows active tab
- [ ] Back button behavior consistent
- [ ] Breadcrumbs show path (Web only)

### D. Form Consistency
- [ ] Labels above fields
- [ ] Inline validation below fields
- [ ] Error summary at top (long forms)
- [ ] Primary action bottom-right (Web)
- [ ] Primary action sticky bottom (Mobile)
- [ ] Dirty state confirmation works

### E. List Consistency
- [ ] Toolbar at top (search, filters, add)
- [ ] Status badges in rows
- [ ] Actions in rightmost column (Web)
- [ ] Swipe actions left/right (Mobile)
- [ ] Pagination at bottom

### F. State Consistency
- [ ] Loading: Spinner + message
- [ ] Empty: Icon + message + CTA
- [ ] Error: Alert + retry button
- [ ] Success: Display content

---

## 13. ANTI-PATTERNS TO AVOID

### 🚫 FORBIDDEN Patterns
```razor
<!-- ❌ WRONG: Inline styles -->
<div style="margin: 16px; color: #fff;">

<!-- ❌ WRONG: Page-level CSS -->
<style>
    .my-button { background: red; }
</style>

<!-- ❌ WRONG: Raw controls -->
<input type="text" placeholder="Name" />
<button>Submit</button>

<!-- ❌ WRONG: Commented-out sections -->
@* <div class="important-feature">
    <!-- This was working before -->
</div> *@

<!-- ❌ WRONG: Conditional compilation to hide UI -->
#if false
    <div>@* Feature disabled *@</div>
#endif

<!-- ❌ WRONG: Duplicate components -->
<!-- Don't create RestaurantCard, MenuCard, OrderCard -->
<!-- Use one GSCard with templates -->
```

### ✅ CORRECT Patterns
```razor
<!-- ✅ CORRECT: Use tokens -->
<div class="gs-card">

<!-- ✅ CORRECT: Use base components -->
<GSTextField Label="Name" @bind-Value="model.Name" />
<GSButton Text="Submit" OnClick="@Submit" />

<!-- ✅ CORRECT: Template reuse -->
<GSCard Title="@item.Name">
    <Content>@item.Description</Content>
</GSCard>
```

---

## 14. TRACEABILITY MATRIX

| Requirement | Web Component | Mobile Component | Test | Status |
|-------------|---------------|------------------|------|--------|
| User can view restaurants | RestaurantList.razor | RestaurantListMobile.razor | RestaurantListTests.cs | 🔴 TODO |
| User can add restaurant | RestaurantForm.razor | RestaurantForm.razor | RestaurantFormTests.cs | 🔴 TODO |
| User can edit restaurant | RestaurantForm.razor | RestaurantForm.razor | RestaurantFormTests.cs | 🔴 TODO |
| User can delete restaurant | RestaurantList.razor | RestaurantListMobile.razor | RestaurantDeleteTests.cs | 🔴 TODO |
| ... | ... | ... | ... | ... |

*To be populated during implementation*

---

## 15. MIGRATION FROM EXISTING CODE (IF APPLICABLE)

### If source code exists later:

#### Step 1: Audit Existing Code
```powershell
# Find all inline styles
Get-ChildItem -Recurse -Include *.razor | Select-String 'style="'

# Find all raw inputs
Get-ChildItem -Recurse -Include *.razor | Select-String '<input|<button|<select|<textarea'

# Find all page-level CSS
Get-ChildItem -Recurse -Include *.razor.css
```

#### Step 2: Create Migration Plan
```markdown
# violations_found.md
- File: Pages/Restaurants.razor
  - Line 45: Inline style on <div>
  - Line 67: Raw <input> element
  - Fix: Replace with GSTextField

- File: Pages/Orders.razor.css
  - Page-level CSS detected
  - Fix: Move to tokens.css or remove
```

#### Step 3: Incremental Migration
```
1. Don't rewrite everything at once
2. Migrate one page at a time
3. Use feature flags to A/B test
4. Keep old code until new is validated
```

---

## 16. DOCUMENTATION REQUIREMENTS

### Required Documentation Files
```
📁 docs/
├── ui-ux/
│   ├── design-system.md         ✅ CREATE (this file basis)
│   ├── component-library.md     ✅ CREATE (Base Components catalog)
│   ├── page-templates.md        ✅ CREATE (Template usage)
│   ├── theme-guide.md           ✅ CREATE (Dark theme specifics)
│   └── accessibility.md         ✅ CREATE (A11y guidelines)
├── audit/
│   ├── ui_audit_report.md       ✅ CREATE (after each gate)
│   ├── violation_list.md        ✅ CREATE (P0/P1/P2)
│   └── traceability_matrix.md   ✅ CREATE (req → impl → test)
└── guides/
    ├── web-development.md       ✅ CREATE (Web-specific patterns)
    └── mobile-development.md    ✅ CREATE (Mobile-specific patterns)
```

---

## 17. DECISION LOG

| Date | Decision | Rationale | Impact |
|------|----------|-----------|--------|
| 2026-01-17 | Use Radzen FREE only | Budget constraint | Must verify all needed components exist in FREE tier |
| 2026-01-17 | Material3 Dark theme only | Business requirement | Simpler theme management |
| 2026-01-17 | No inline CSS | Maintainability + consistency | All styles via tokens/classes |
| 2026-01-17 | One primary action per screen | UX clarity | Prevents action overload |
| 2026-01-17 | Mobile-first approach | Growing mobile usage | Web is enhancement of mobile |

---

## 18. RISKS & MITIGATIONS

| Risk | Probability | Impact | Mitigation |
|------|-------------|--------|------------|
| Radzen FREE missing needed component | Medium | High | Audit Radzen FREE component list before step 3 |
| Design tokens conflict with Radzen defaults | Low | Medium | Use CSS custom properties with `--gs-` prefix |
| Mobile keyboard covers inputs | High | High | Implement sticky CTA with keyboard detection |
| Performance issues on large lists | Medium | Medium | Implement virtualization (RadzenDataGrid has this) |
| Accessibility gaps in Radzen | Low | Medium | Add ARIA labels manually where needed |

---

## 19. SUCCESS CRITERIA

### Definition of Done (UI/UX)
- [ ] A. No inline styles in any .razor file
- [ ] B. No page-level CSS without architectural justification
- [ ] C. No raw input/button/select/textarea elements
- [ ] D. All pages have App Shell (topbar/sidebar or top app bar/bottom nav)
- [ ] E. All pages have Page Header with title + primary CTA
- [ ] F. All pages have 4 states (loading/empty/error/success)
- [ ] G. All forms validate inline
- [ ] H. All lists have toolbar + pagination
- [ ] I. Mobile layout differs from Web layout
- [ ] J. Keyboard navigation works
- [ ] K. WCAG AA color contrast
- [ ] L. Build succeeds
- [ ] M. Tests pass
- [ ] N. Lighthouse > 90

---

## 20. NEXT STEPS

### 🛑 STOP HERE - AWAITING USER DECISION

**Options:**
1. **Approve Plan** → Proceed to Step 1 (Project Initialization)
2. **Request Changes** → Specify which sections need revision
3. **Ask Questions** → Clarify any unclear points
4. **Start Partial** → Execute specific steps only (e.g., just design system)

**Recommended Next Action:**
```powershell
# If approved, start with:
1. Create solution structure (Step 1)
2. Install Radzen and verify FREE components (Step 1)
3. Create design tokens (Step 2)
4. Build first base component (Step 3)
```

**Questions to Answer Before Proceeding:**
1. Do you have the full functional specification for GASTRO-SPOT features?
2. Should we create the project structure now or wait?
3. Are there any additional UI requirements not in the documentation?
4. Do you want to see a Radzen FREE component compatibility audit first?

---

## APPENDIX A: RADZEN FREE COMPONENTS CHECKLIST

| Component | FREE? | Needed? | Alternative if Paid |
|-----------|-------|---------|-------------------|
| RadzenButton | ✅ Yes | ✅ Yes | - |
| RadzenTextBox | ✅ Yes | ✅ Yes | - |
| RadzenDropDown | ✅ Yes | ✅ Yes | - |
| RadzenDataGrid | ✅ Yes | ✅ Yes | - |
| RadzenCard | ✅ Yes | ✅ Yes | - |
| RadzenAlert | ✅ Yes | ✅ Yes | - |
| RadzenBadge | ✅ Yes | ✅ Yes | - |
| RadzenDialog | ✅ Yes | ✅ Yes | - |
| RadzenPanelMenu | ✅ Yes | ✅ Yes | - |
| RadzenProgressBarCircular | ✅ Yes | ✅ Yes | - |
| RadzenSteps | ✅ Yes | ⚠️ Maybe | Custom stepper if paid |
| RadzenFileInput | ✅ Yes | ✅ Yes | - |
| RadzenDatePicker | ✅ Yes | ✅ Yes | - |

**Action Required:** Verify this list against official Radzen documentation before Step 3.

---

## APPENDIX B: RESPONSIVE BREAKPOINT BEHAVIOR

| Breakpoint | Width | Layout | Primary Action | Navigation |
|------------|-------|--------|---------------|------------|
| XL | 1920px+ | Desktop (max 1400px content) | Top-right or bottom-right | Sidebar expanded |
| LG | 1400-1919px | Desktop (full width) | Top-right or bottom-right | Sidebar expanded |
| MD | 1024-1399px | Desktop (full width) | Top-right or bottom-right | Sidebar collapsible |
| SM | 768-1023px | Tablet (full width) | Bottom-right | Sidebar collapsed (icons) |
| XS | <768px | Mobile | Sticky bottom (full width) | Bottom navigation |

---

## APPENDIX C: COLOR PALETTE (Material3 Dark)

```css
/* Primary Colors */
--gs-primary-50: #F3E5F5;
--gs-primary-100: #E1BEE7;
--gs-primary-200: #CE93D8;
--gs-primary-300: #BA68C8;
--gs-primary-400: #AB47BC;
--gs-primary-500: #9C27B0;    /* Main primary */
--gs-primary-600: #8E24AA;
--gs-primary-700: #7B1FA2;
--gs-primary-800: #6A1B9A;
--gs-primary-900: #4A148C;

/* Neutrals (Dark theme) */
--gs-neutral-50: #FAFAFA;
--gs-neutral-100: #F5F5F5;
--gs-neutral-200: #EEEEEE;
--gs-neutral-300: #E0E0E0;
--gs-neutral-400: #BDBDBD;
--gs-neutral-500: #9E9E9E;
--gs-neutral-600: #757575;
--gs-neutral-700: #616161;
--gs-neutral-800: #424242;
--gs-neutral-900: #212121;

/* Semantic Colors */
--gs-success: #4CAF50;
--gs-warning: #FF9800;
--gs-error: #F44336;
--gs-info: #2196F3;
```

---

**END OF AUDIT PLAN**

**Status:** ✅ COMPLETE - READY FOR REVIEW  
**Next Action:** AWAIT USER DECISION
