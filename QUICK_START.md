# GASTRO-SPOT: Quick Start Guide

## 🚀 Running the Application

### Prerequisites
- .NET 10.0 SDK installed
- Windows, macOS, or Linux
- Modern web browser (Chrome, Edge, Firefox)

### Start the Web Application
```powershell
cd GastroSpot.Web
dotnet run
```

Open browser: **http://localhost:5103**

### Build Solution
```powershell
# Web app only (recommended for now)
dotnet build GastroSpot.Web\GastroSpot.Web.csproj

# Full solution (MAUI has known issue)
dotnet build GastroSpot.sln
```

---

## 📁 Project Structure

```
GastroSpot.Web/          → Blazor Web App (✅ WORKING)
├── Components/
│   ├── Layout/          → App Shell (Topbar, Sidebar, NavMenu)
│   └── Pages/           → Routable pages (Home, etc.)
└── wwwroot/css/         → Design System CSS

GastroSpot.Shared/       → Reusable Components (✅ WORKING)
├── Components/Base/     → GSButton, GSTextField, GSCard
├── Components/Layout/   → (Future: shared layouts)
└── Components/Templates/→ (Future: page templates)

GastroSpot.MauiApp/      → Mobile App (⚠️ NEEDS FIX)
```

---

## 🎨 Using the Design System

### Colors (CSS Variables)
```css
color: var(--gs-color-primary);        /* Purple */
color: var(--gs-color-secondary);      /* Teal */
color: var(--gs-color-success);        /* Green */
color: var(--gs-color-error);          /* Red */
background: var(--gs-color-surface);   /* Dark surface */
```

### Spacing
```css
margin: var(--gs-spacing-md);    /* 16px */
padding: var(--gs-spacing-lg);   /* 24px */
gap: var(--gs-spacing-sm);       /* 8px */
```

### Base Components
```razor
@using GastroSpot.Shared.Components.Base

<!-- Button -->
<GSButton Text="Save" Icon="save" ButtonStyle="ButtonStyle.Primary" />

<!-- Text Field -->
<GSTextField Label="Name" @bind-Value="name" Required="true" />

<!-- Card -->
<GSCard Title="My Card">
    <BodyContent>
        <p>Card content here</p>
    </BodyContent>
</GSCard>
```

---

## 📝 Creating New Pages

### 1. Create Page File
Location: `GastroSpot.Web/Components/Pages/YourPage.razor`

```razor
@page "/your-route"
@using GastroSpot.Shared.Components.Base

<PageTitle>Your Page - GASTRO-SPOT</PageTitle>

<div class="gs-page-header">
    <h1>Your Page Title</h1>
    <div class="gs-page-header-actions">
        <GSButton Text="Primary Action" ButtonStyle="ButtonStyle.Primary" />
    </div>
</div>

<div class="gs-content">
    <GSCard Title="Main Content">
        <BodyContent>
            <!-- Your content here -->
        </BodyContent>
    </GSCard>
</div>

@code {
    // Component logic
}
```

### 2. Add to Navigation
Update: `GastroSpot.Web/Components/Layout/NavMenu.razor`

```razor
<RadzenPanelMenuItem Text="Your Page" Icon="your_icon" Path="/your-route" />
```

---

## 🎯 Component Library

### GSButton
```razor
<!-- Primary filled button -->
<GSButton Text="Save" ButtonStyle="ButtonStyle.Primary" />

<!-- Secondary outlined button -->
<GSButton Text="Cancel" 
          ButtonStyle="ButtonStyle.Secondary" 
          Variant="Variant.Outlined" />

<!-- Icon button -->
<GSButton Icon="add" ButtonStyle="ButtonStyle.Primary" />

<!-- With click handler -->
<GSButton Text="Click Me" OnClick="@HandleClick" />
```

### GSTextField
```razor
<!-- Basic text field -->
<GSTextField Label="Name" @bind-Value="model.Name" />

<!-- Required field with placeholder -->
<GSTextField Label="Email" 
             @bind-Value="model.Email" 
             Required="true"
             Placeholder="Enter email..." />

<!-- With error -->
<GSTextField Label="Phone" 
             @bind-Value="model.Phone"
             HasError="true"
             ErrorMessage="Invalid phone number" />

<!-- With helper text -->
<GSTextField Label="Username" 
             @bind-Value="model.Username"
             HelperText="Must be unique" />
```

### GSCard
```razor
<!-- Simple card with title -->
<GSCard Title="Card Title">
    <BodyContent>
        <p>Content goes here</p>
    </BodyContent>
</GSCard>

<!-- Card with header actions -->
<GSCard Title="Settings">
    <HeaderActions>
        <GSButton Icon="edit" Variant="Variant.Text" />
    </HeaderActions>
    <BodyContent>
        <p>Settings content</p>
    </BodyContent>
</GSCard>

<!-- Card with footer -->
<GSCard Title="Form">
    <BodyContent>
        <!-- Form fields -->
    </BodyContent>
    <FooterContent>
        <GSButton Text="Submit" ButtonStyle="ButtonStyle.Primary" />
    </FooterContent>
</GSCard>
```

---

## 🎨 Radzen Components Available (FREE)

### Buttons
```razor
<RadzenButton Text="Click" ButtonStyle="ButtonStyle.Primary" />
```

### Forms
```razor
<RadzenTextBox @bind-Value="text" />
<RadzenNumeric @bind-Value="number" />
<RadzenDropDown Data="@items" @bind-Value="selected" />
<RadzenDatePicker @bind-Value="date" />
<RadzenCheckBox @bind-Value="isChecked" />
```

### Layout
```razor
<RadzenRow>
    <RadzenColumn Size="6">Left</RadzenColumn>
    <RadzenColumn Size="6">Right</RadzenColumn>
</RadzenRow>

<RadzenStack Orientation="Orientation.Horizontal" Gap="1rem">
    <div>Item 1</div>
    <div>Item 2</div>
</RadzenStack>
```

### Data Display
```razor
<RadzenDataGrid Data="@items" TItem="Restaurant">
    <Columns>
        <RadzenDataGridColumn Property="Name" Title="Name" />
    </Columns>
</RadzenDataGrid>

<RadzenBadge Text="New" />
<RadzenAlert AlertStyle="AlertStyle.Success" Text="Success!" />
```

---

## 📐 Layout Guidelines

### Web Layout
- **Topbar:** 64px height (fixed)
- **Sidebar:** 280px width (collapsible to 72px)
- **Content:** Max-width 1400px, centered
- **Grid:** 12-column system
- **Form Fields:** 6/6 (2 per row) or 12/12 (full width)

### Responsive Breakpoints
- **XS:** < 768px (Mobile layout)
- **SM:** 768px - 1024px (Tablet)
- **MD:** 1024px - 1400px (Desktop)
- **LG:** 1400px - 1920px (Large desktop)
- **XL:** > 1920px (Extra large)

---

## 🔧 Customizing Theme

### Change Font Size
```html
<div data-font="sm">  <!-- Small: 14px base -->
<div data-font="md">  <!-- Medium: 16px base (default) -->
<div data-font="lg">  <!-- Large: 18px base -->
```

### Change Density
```html
<div data-density="compact">      <!-- Tighter spacing -->
<div data-density="comfortable">  <!-- Normal spacing (default) -->
```

---

## 🐛 Troubleshooting

### Build Errors
```powershell
# Clean and rebuild
dotnet clean
dotnet build
```

### Port Already in Use
Edit `GastroSpot.Web/Properties/launchSettings.json`:
```json
"applicationUrl": "http://localhost:5104"
```

### Components Not Found
Make sure `_Imports.razor` includes:
```razor
@using GastroSpot.Shared.Components.Base
@using Radzen.Blazor
```

### CSS Not Loading
1. Check `App.razor` includes CSS files
2. Run `dotnet clean && dotnet build`
3. Hard refresh browser (Ctrl+F5)

---

## 📚 Next Steps

1. **Create Page Templates** (see `UI_UX_AUDIT_PLAN.md` Step 6)
2. **Build Restaurant Management** (List, Form, Details)
3. **Build Menu Management**
4. **Build Order Management**
5. **Create Reports & Analytics**

---

## 📖 Documentation Files

- `UI_UX_AUDIT_PLAN.md` - Complete 30-day implementation plan
- `BUILD_REPORT.md` - What's been built so far
- This file - Quick reference guide

---

## 🎓 Learning Resources

### Radzen Blazor
- Demos: https://blazor.radzen.com/
- Docs: https://www.radzen.com/documentation/blazor/

### Blazor
- Official: https://learn.microsoft.com/en-us/aspnet/core/blazor/

### Material Design 3
- Guidelines: https://m3.material.io/

---

**Happy Coding! 🚀**
