{{/* The name of the chart. */}}
{{- define "showrunner-operator.name" -}}
{{- default .Chart.Name .Values.nameOverride | trunc 63 | trimSuffix "-" -}}
{{- end -}}

{{/* The full name of the release's resources. */}}
{{- define "showrunner-operator.fullname" -}}
{{- if .Values.fullnameOverride -}}
{{- .Values.fullnameOverride | trunc 63 | trimSuffix "-" -}}
{{- else -}}
{{- $name := default .Chart.Name .Values.nameOverride -}}
{{- if contains $name .Release.Name -}}
{{- .Release.Name | trunc 63 | trimSuffix "-" -}}
{{- else -}}
{{- printf "%s-%s" .Release.Name $name | trunc 63 | trimSuffix "-" -}}
{{- end -}}
{{- end -}}
{{- end -}}

{{/* The chart label. */}}
{{- define "showrunner-operator.chart" -}}
{{- printf "%s-%s" .Chart.Name .Chart.Version | replace "+" "_" | trunc 63 | trimSuffix "-" -}}
{{- end -}}

{{/* Labels on every resource. */}}
{{- define "showrunner-operator.labels" -}}
helm.sh/chart: {{ include "showrunner-operator.chart" . }}
{{ include "showrunner-operator.selectorLabels" . }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
app.kubernetes.io/part-of: showrunner
{{- end -}}

{{/* Labels that select the operator's pods. */}}
{{- define "showrunner-operator.selectorLabels" -}}
app.kubernetes.io/name: {{ include "showrunner-operator.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}

{{/* The name of the service account. */}}
{{- define "showrunner-operator.serviceAccountName" -}}
{{- if .Values.serviceAccount.create -}}
{{- default (include "showrunner-operator.fullname" .) .Values.serviceAccount.name -}}
{{- else -}}
{{- default "default" .Values.serviceAccount.name -}}
{{- end -}}
{{- end -}}

{{/* Whether control rooms are on: "true" or "false". The operator's setting and the rights it needs both read this, so they cannot disagree. */}}
{{- define "showrunner-operator.controlRoomsEnabled" -}}
{{- $enabled := (.Values.controlRooms).enabled | default false | toString | trim | lower | default "false" -}}
{{- if not (has $enabled (list "true" "false")) -}}
{{- fail (printf "controlRooms.enabled is %q; it has to be true or false" $enabled) -}}
{{- end -}}
{{- $enabled -}}
{{- end -}}

{{/* The number of operator replicas. The operator does not elect a leader, so every replica would act on the same resources. */}}
{{- define "showrunner-operator.replicaCount" -}}
{{- if gt (int .Values.replicaCount) 1 -}}
{{- fail (printf "replicaCount is %v; it can be at most 1, because the operator does not elect a leader and every replica would act" .Values.replicaCount) -}}
{{- end -}}
{{- .Values.replicaCount -}}
{{- end -}}
